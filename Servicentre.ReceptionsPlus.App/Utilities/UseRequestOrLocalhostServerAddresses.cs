namespace Servicentre.ReceptionsPlus.App.Utilities;
public static class HostBuilderExtensions {
    public static IHostBuilder UseRequestOrLocalhostServerAddresses(this IHostBuilder builder) {
        if (builder is null)
            throw new ArgumentNullException(nameof(builder));
        return builder.ConfigureServices(services =>
            services.AddTransient<IStartupFilter, RequestOrLocalhostServerAddressesStartupFilter>()
        );
    }
}