using Microsoft.AspNetCore.Hosting.Server.Features;

namespace Servicentre.ReceptionsPlus.App.Utilities;
public class RequestOrLocalhostServerAddressesStartupFilter: IStartupFilter {
    public Action<IApplicationBuilder> Configure(Action<IApplicationBuilder> next) => appBuilder => {
        var origin = appBuilder.ServerFeatures.Get<IServerAddressesFeature>();
        appBuilder.ServerFeatures.Set<IServerAddressesFeature>(
            new RequestOrLocalhostServerAddressesFeature(origin,
                appBuilder.ApplicationServices.GetRequiredService<IHttpContextAccessor>()
            )
        );
        next(appBuilder);
    };
}
