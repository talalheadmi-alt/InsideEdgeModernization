using Acuative.InsideEdge.Application;
using Acuative.InsideEdge.Application.Common.Exceptions;
using Acuative.InsideEdge.Application.Identity;
using Acuative.InsideEdge.Application.Setup.Labor.Contracts;
using Acuative.InsideEdge.Application.Setup.Labor.Persistence;
using Acuative.InsideEdge.Application.Setup.Labor.Services;
using Acuative.InsideEdge.Domain.Identity;
using Acuative.InsideEdge.SharedKernel.Results;

namespace Acuative.InsideEdge.UnitTests.Application;

/// <summary>The legacy save rules of the labor rate grid (usp_ClientContractLaborRates modes SCM and SFA) and its permission.</summary>
public sealed class LaborRateServiceTests
{
    private static readonly byte[] Version = [0, 0, 0, 0, 0, 0, 9, 1];
    private readonly FakeLaborRateDb _db = new();
    private readonly FakeOperationPermissions _permissions = new();
    private readonly MultiUnitOfWork _unitOfWork = new();
    private readonly LaborRateService _service;

    public LaborRateServiceTests()
    {
        DependencyInjection.ConfigureValidation();
        _permissions.Operations[(LegacyMenus.LaborRatesMenu, LegacyMenus.LaborRatesOperation)] = PermissionLevel.Update;
        _db.Contracts[(19, "ATTS001")] = new LaborRateContractFacts(19, "AT&T SOLUTIONS", "ATTS001", "PITNEY BOWES", false);
        _db.Contracts[(19, "ATTS002")] = new LaborRateContractFacts(19, "AT&T SOLUTIONS", "ATTS002", "W.W. GRAINGER", false);
        _db.Rates[(19, "ATTS002")] = [Rate(1, 9, 250m, 3m), Rate(2, 9, 125m, 2m)];
        _db.Rates[(-1, "DEFAULT")] = [Rate(1, 1, 250m, 3m), Rate(1, 2, 250m, 3m), Rate(2, 1, 150m, 2m)];
        _service = new LaborRateService(_unitOfWork, _db, _db, _permissions, new FakeCurrentUser(42));
    }

    private static LaborRateDto Rate(int day, int hour, decimal rate, decimal hours) =>
        new() { DayId = day, HourId = hour, StraightTimeRate = rate, MinimumBillingHours = hours, RowVersion = Version };

    private static LaborRateCellRequest Cell(int? day, int? hour, decimal? rate = 100m, decimal? hours = 2m, byte[]? version = null) =>
        new() { DayId = day, HourId = hour, StraightTimeRate = rate, MinimumBillingHours = hours, RowVersion = version };

    private static SaveLaborRatesRequest Save(params LaborRateCellRequest[] cells) =>
        new() { ClientId = 19, ContractCd = "ATTS001", Rates = cells };

    private static string[] Errors<T>(Result<T> result, string field)
    {
        Assert.True(result.IsFailure, "Expected a validation failure.");
        Assert.Equal("validation.failed", result.Error.Code);
        return result.Error.ValidationErrors!.GetValueOrDefault(field) ?? [];
    }

    [Fact]
    public async Task The_rates_need_the_labor_rates_sub_form_permission()
    {
        _permissions.Operations.Clear();

        var read = await _service.GetSheetAsync(19, "ATTS001");
        var save = await _service.SaveAsync(Save(Cell(1, 1)));

        Assert.Equal(ErrorType.Forbidden, read.Error.Type);
        Assert.Equal(LaborRateService.ForbiddenCode, read.Error.Code);
        Assert.Equal("You do not have permission to view labor rates (Client Profile, labor rates).", read.Error.Message);
        Assert.Equal("You do not have permission to change labor rates (Client Profile, labor rates).", save.Error.Message);
        Assert.Empty(_db.Saved);
    }

    [Fact]
    public async Task View_reads_the_rates_but_cannot_save_or_copy()
    {
        _permissions.Operations[(LegacyMenus.LaborRatesMenu, LegacyMenus.LaborRatesOperation)] = PermissionLevel.View;

        var read = await _service.GetSheetAsync(19, " ATTS002 ");
        var save = await _service.SaveAsync(Save(Cell(1, 1)));
        var copy = await _service.CopyAsync(new CopyLaborRatesRequest { ClientId = 19, ContractCd = "ATTS001", UseStandardRates = true });

        Assert.True(read.IsSuccess);
        Assert.Equal(2, read.Value.Rates.Count);
        Assert.Equal(("ATTS002", "AT&T SOLUTIONS", false), (read.Value.ContractCd, read.Value.ClientName, read.Value.IsFinalized));
        Assert.Equal(ErrorType.Forbidden, save.Error.Type);
        Assert.Equal(ErrorType.Forbidden, copy.Error.Type);
    }

    [Fact]
    public async Task An_unknown_contract_is_not_found()
    {
        var result = await _service.GetSheetAsync(19, "NOPE");

        Assert.Equal("record.not_found", result.Error.Code);
    }

    [Fact]
    public async Task Save_changes_writes_every_cell_and_counts_the_hours()
    {
        var result = await _service.SaveAsync(Save(Cell(1, 9, 95.5m, 2m, Version), Cell(2, 9, 95.5m, 2m, Version), Cell(1, 10, 80m, 1.5m)));

        Assert.True(result.IsSuccess);
        Assert.Equal(2, result.Value.ProcessedHours);
        var saved = Assert.Single(_db.Saved);
        Assert.Equal((19, "ATTS001", 42), (saved.ClientId, saved.ContractCd, saved.UserId));
        Assert.Equal(
            [new LaborRateCellValues(1, 9, 95.5m, 2m, Version), new LaborRateCellValues(2, 9, 95.5m, 2m, Version), new LaborRateCellValues(1, 10, 80m, 1.5m, null)],
            saved.Cells.ToArray());
        Assert.Equal(1, _unitOfWork.Transactions);
        Assert.Equal("ATTS001", result.Value.Sheet.ContractCd);
    }

    [Fact]
    public async Task Nothing_to_save_is_refused_like_legacy_message_137()
    {
        var result = await _service.SaveAsync(Save());

        Assert.Equal(["There are no labor rate changes to save."], Errors(result, "Rates"));
    }

    [Fact]
    public async Task Days_hours_and_values_follow_the_legacy_grid()
    {
        var result = await _service.SaveAsync(Save(
            Cell(0, 1), Cell(9, 1), Cell(1, 0), Cell(1, 25), Cell(1, 1), Cell(1, 1), Cell(2, 1, 1000m), Cell(3, 1, 10m, 1.005m), Cell(4, 1, -5m), Cell(5, 1, null)));

        Assert.Equal(
            [
                "The day must be 1 (Sunday) to 8 (Holiday).",
                "The hour must be 1 (12-1AM) to 24 (11-12AM).",
                "Each day and hour can be sent only once.",
                "Enter Rate/Min and Hrs from 0 to 999.99 with at most 2 decimals.",
            ],
            Errors(result, "Rates"));
        Assert.Empty(_db.Saved);
    }

    [Fact]
    public async Task At_most_one_grid_of_rates_is_saved_at_once()
    {
        var cells = Enumerable.Range(0, 193).Select(i => Cell(i % 8 + 1, i / 8 + 1)).ToArray();

        var result = await _service.SaveAsync(Save(cells));

        Assert.Equal(["At most 192 labor rates (24 hours on 8 days) can be saved at once."], Errors(result, "Rates"));
    }

    [Fact]
    public async Task Zero_hours_of_an_unchanged_day_are_saved_as_read()
    {
        var result = await _service.SaveAsync(Save(Cell(1, 1, 250m, 0m, Version)));

        Assert.True(result.IsSuccess);
    }

    [Fact]
    public async Task A_finalized_contract_is_read_only()
    {
        _db.Contracts[(19, "ATTS001")] = _db.Contracts[(19, "ATTS001")] with { IsFinalized = true };

        var save = await _service.SaveAsync(Save(Cell(1, 1)));
        var copy = await _service.CopyAsync(new CopyLaborRatesRequest { ClientId = 19, ContractCd = "ATTS001", UseStandardRates = true });

        Assert.Equal(LaborRateService.ContractFinalizedCode, save.Error.Code);
        Assert.Equal("This contract is finalized, so its labor rates cannot be changed.", save.Error.Message);
        Assert.Equal(LaborRateService.ContractFinalizedCode, copy.Error.Code);
        Assert.Empty(_db.Saved);
        Assert.Empty(_db.Copies);
    }

    [Fact]
    public async Task A_cell_changed_by_another_user_is_a_concurrency_conflict()
    {
        _db.SaveException = new ConcurrencyConflictException("stale");

        var result = await _service.SaveAsync(Save(Cell(1, 9, 95m, 2m, [1, 2, 3])));

        Assert.Equal("record.concurrency_conflict", result.Error.Code);
    }

    [Fact]
    public async Task Copy_needs_another_contract_with_its_client()
    {
        var missing = await _service.CopyAsync(new CopyLaborRatesRequest { ClientId = 19, ContractCd = "ATTS001" });
        var same = await _service.CopyAsync(new CopyLaborRatesRequest { ClientId = 19, ContractCd = "ATTS001", FromClientId = 19, FromContractCd = "atts001" });

        Assert.Equal(["Enter the contract to copy the labor rates from."], Errors(missing, "FromContractCd"));
        Assert.Equal(["Enter the client to copy the labor rates from."], Errors(missing, "FromClientId"));
        Assert.Equal(["Select a different contract to copy the labor rates from."], Errors(same, "FromContractCd"));
        Assert.Empty(_db.Copies);
    }

    [Fact]
    public async Task An_unknown_source_contract_offers_the_standard_rates()
    {
        var result = await _service.CopyAsync(new CopyLaborRatesRequest { ClientId = 19, ContractCd = "ATTS001", FromClientId = 77, FromContractCd = "OLD" });

        Assert.Equal(LaborRateService.CopySourceNotFoundCode, result.Error.Code);
        Assert.Equal(ErrorType.NotFound, result.Error.Type);
        Assert.Empty(_db.Copies);
    }

    [Fact]
    public async Task Copy_replaces_the_rates_with_another_contract()
    {
        var result = await _service.CopyAsync(new CopyLaborRatesRequest { ClientId = 19, ContractCd = "ATTS001", FromClientId = 19, FromContractCd = " atts002 " });

        Assert.True(result.IsSuccess);
        Assert.Equal(2, result.Value.CopiedRates);
        Assert.Equal((19, "ATTS001", 19, "ATTS002", 42), Assert.Single(_db.Copies));
        Assert.Equal(2, result.Value.Sheet.Rates.Count);
    }

    [Fact]
    public async Task The_standard_rates_are_client_minus_one_contract_default()
    {
        var result = await _service.CopyAsync(new CopyLaborRatesRequest { ClientId = 19, ContractCd = "ATTS001", UseStandardRates = true });

        Assert.True(result.IsSuccess);
        Assert.Equal(3, result.Value.CopiedRates);
        Assert.Equal((19, "ATTS001", -1, "DEFAULT", 42), Assert.Single(_db.Copies));
    }

    [Fact]
    public async Task A_source_without_rates_copies_nothing()
    {
        _db.Contracts[(20, "EMPTY")] = new LaborRateContractFacts(20, "OTHER", "EMPTY", null, false);

        var result = await _service.CopyAsync(new CopyLaborRatesRequest { ClientId = 19, ContractCd = "ATTS001", FromClientId = 20, FromContractCd = "EMPTY" });

        Assert.Equal(LaborRateService.CopySourceEmptyCode, result.Error.Code);
        Assert.Equal("The contract to copy from has no labor rates.", result.Error.Message);
    }

    [Fact]
    public async Task Clients_are_found_by_id_or_by_the_first_letters_of_the_name()
    {
        Assert.Empty((await _service.SearchClientsAsync("  ")).Value);
        Assert.Null(_db.LastClientSearch);

        await _service.SearchClientsAsync(" 19 ");
        Assert.Equal((19, "19", 50), _db.LastClientSearch);

        await _service.SearchClientsAsync("at&t");
        Assert.Equal(((int?)null, "at&t", 50), _db.LastClientSearch);
    }
}

/// <summary>In-memory client contracts and labor rates, with the writes that were asked for.</summary>
internal sealed class FakeLaborRateDb : ILaborRateQueries, ILaborRateStore
{
    public sealed record SavedRates(int ClientId, string ContractCd, IReadOnlyList<LaborRateCellValues> Cells, int UserId);

    public Dictionary<(int ClientId, string ContractCd), LaborRateContractFacts> Contracts { get; } = new();

    public Dictionary<(int ClientId, string ContractCd), List<LaborRateDto>> Rates { get; } = new();

    public List<SavedRates> Saved { get; } = [];

    public List<(int ClientId, string ContractCd, int FromClientId, string FromContractCd, int UserId)> Copies { get; } = [];

    public Exception? SaveException { get; set; }

    public (int? ClientId, string? Name, int Take)? LastClientSearch { get; private set; }

    public Task<LaborRateContractFacts?> FindContractAsync(int clientId, string contractCd, CancellationToken ct = default) =>
        Task.FromResult(Contracts.Where(c => c.Key.ClientId == clientId && string.Equals(c.Key.ContractCd, contractCd.Trim(), StringComparison.OrdinalIgnoreCase))
            .Select(c => (LaborRateContractFacts?)c.Value).FirstOrDefault());

    public Task<IReadOnlyList<LaborRateDto>> GetRatesAsync(int clientId, string contractCd, CancellationToken ct = default) =>
        Task.FromResult<IReadOnlyList<LaborRateDto>>(Rates.GetValueOrDefault((clientId, contractCd)) ?? []);

    public Task<IReadOnlyList<LaborRateClientOption>> SearchClientsAsync(int? clientId, string? namePrefix, int take, CancellationToken ct = default)
    {
        LastClientSearch = (clientId, namePrefix, take);
        return Task.FromResult<IReadOnlyList<LaborRateClientOption>>([new LaborRateClientOption(19, "AT&T SOLUTIONS", "Y")]);
    }

    public Task<IReadOnlyList<LaborRateContractOption>> GetContractsAsync(int clientId, CancellationToken ct = default) =>
        Task.FromResult<IReadOnlyList<LaborRateContractOption>>([]);

    public Task SaveRatesAsync(int clientId, string contractCd, IReadOnlyList<LaborRateCellValues> cells, int userId, CancellationToken ct = default)
    {
        if (SaveException is not null)
        {
            throw SaveException;
        }

        Saved.Add(new SavedRates(clientId, contractCd, cells, userId));
        return Task.CompletedTask;
    }

    public Task<int> CopyRatesAsync(int clientId, string contractCd, int fromClientId, string fromContractCd, int userId, CancellationToken ct = default)
    {
        var source = Rates.GetValueOrDefault((fromClientId, fromContractCd)) ?? [];
        if (source.Count > 0)
        {
            Copies.Add((clientId, contractCd, fromClientId, fromContractCd, userId));
            Rates[(clientId, contractCd)] = source.Select(rate => new LaborRateDto
            {
                DayId = rate.DayId, HourId = rate.HourId, StraightTimeRate = rate.StraightTimeRate, MinimumBillingHours = rate.MinimumBillingHours,
                LastUpdateUserId = userId, RowVersion = [9],
            }).ToList();
        }

        return Task.FromResult(source.Count);
    }
}
