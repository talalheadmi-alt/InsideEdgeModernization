namespace Acuative.InsideEdge.WebApi.Endpoints;

internal static class EndpointGroupExtensions
{
    public static IEndpointRouteBuilder MapEndpointGroups(this IEndpointRouteBuilder app)
    {
        ArgumentNullException.ThrowIfNull(app);

        var groupTypes = typeof(IEndpointGroup).Assembly.GetTypes()
            .Where(type => type is { IsClass: true, IsAbstract: false } && type.IsAssignableTo(typeof(IEndpointGroup)))
            .OrderBy(type => type.FullName, StringComparer.Ordinal);

        foreach (var type in groupTypes)
        {
            var group = (IEndpointGroup)Activator.CreateInstance(type)!;
            group.Map(app);
        }

        return app;
    }
}
