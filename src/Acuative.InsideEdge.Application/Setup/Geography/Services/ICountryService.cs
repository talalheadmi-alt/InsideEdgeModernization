using Acuative.InsideEdge.Application.Common.Services;
using Acuative.InsideEdge.Application.Setup.Geography.Contracts;
using Acuative.InsideEdge.Domain.Setup.Geography;

namespace Acuative.InsideEdge.Application.Setup.Geography.Services;

public interface ICountryService : IGenericService<Country, CountryDto, CreateCountryRequest, UpdateCountryRequest>
{
}
