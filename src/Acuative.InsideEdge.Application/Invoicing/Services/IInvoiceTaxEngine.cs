using Acuative.InsideEdge.Application.Invoicing.Contracts;

namespace Acuative.InsideEdge.Application.Invoicing.Services;

/// <summary>Taxes one approved invoice with one engine and saves the tax on its tickets.</summary>
public interface IInvoiceTaxEngine
{
    /// <summary>A <see cref="Interfaces.Integrations.TaxEngines"/> name.</summary>
    string Engine { get; }

    /// <summary>True when the tax was saved; false when the engine had nothing to tax. Throws when the tax call fails.</summary>
    Task<bool> ApplyAsync(int invoiceNumber, IReadOnlyList<InvoiceTaxLine> lines, int employeeId, CancellationToken ct = default);
}
