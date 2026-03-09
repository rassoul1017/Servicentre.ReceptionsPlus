# README
- Reception
	+ View current purchases & process receptions.
		- Automatically pick the received products & place them into either an assembly order, a call (aka. workOrder), or a warehouse (on-hand inventory).

- Collect
	+ Concerns only assembly orders for now.
	+ When a CDP (aka. project manager) needs parts for a project, he'll create an assembly order & add the parts he needs.
	+ Then, he'll check the on-hand inventory & reserve the available quantities if any.
	+ Then, the "Collect" feature of this app is used to easily pick the reserved quantity from the inventory & place them into the assembly order.

- Restock
	+ Concerns only assembly orders for now.
	+ When we want to remove 1..N part(s) from an assembly order to place it back into the on-hand inventory, we use the Restock feature.

## Notes
- When reserving a product qty in an assembly order: 
	+ It increments AssemblageOrdreDetail.QuantiteRes_oad.

- When picking (ie. collect) a product qty in an assembly order: 
	- It decrements AssemblageOrdreDetail.QuantiteRes_oad
	- It creates a trace in AssemblageOrdreProduit: Quantite=1, DateCree=Now, Entrepot={whsCode}
	- It adds a product trail, which adjusts the quantity in Acomba.
		- ProductTrailType: 3 (ajustement)
		- Quantity: -1
		- PTComment: "OA-PROD {oaNo}"
	- It creates a trace in WarehouseTransaction: Quantite=-1, Comment="OA-PROD {oaNo}", ReferenceType="Ordre d'assemblage", Reference="{oaNo}"

- When receiving a product qty from a PO (purchase order):
	+ Which originates from an assembly order:
		- [ ] What happens?


## EfCore & Blazor Server-side
Blazor Server-side: 
App maintains a connection to the server.
"User" state is held in the server's memory (in a circuit).
- Eg. DI service instances scoped to the circuit.
So Blazor requires a special approach to EFCore.
- EFCore relies on a DbContext.
- Supposed to act as a UnitOfWork
	+ ie. short lived.
- Provides "AddDbContext" to setup the context as a scoped service.
- In Blazor S-S, scoped services aren't short-lived.
	+ Scoped service instances are shared across components within the user's circuit.
	+ That's bad since dbContext isn't thread-safe.
	+ So, DbContext can't be:
		- Singleton.
		- Scoped (since shared between components).
		- Transient
			+ Results in a new instance per request, but as components can be long-lived,
				this results in a longer-lived context than intended.

## Workaround 1: create one context per function
```
using var ctx = DbFactory.CreateDbContext();
return await ctx.{Entity}.ToListAsync();
```
- Use a factory `IDbContextFactory<DbContext>` instead of creating the context directly, to make sure it is well configured.

## Workaround 2: create one context per component
- OnInitialized => Context = DbFactory.CreateDbContext();
- public void Dispose() => Context?.Dispose();

## Workaround 3: use DI & create a new scope per function
```
using var scope = serviceProvider.CreateScope();
var dbContext = scope.ServiceProvider.GetRequiredService<DbContext>();
```


## Deploy (32-bit)
- Publish in Visual Studio.
- Copy `\Bin\Release\{target}\publish` to C:\inetpub\wwwroot
- Change appSettings
- Create "logs" dir.
- Check .NET 8.0 is installed:
	+ .NET Desktop Runtime 8 (x86)
	+ ASP.NET Core Runtime 8 > Hosting bundle (x86)
		- Since we're using WebView2 & Windows.Data.Printing APIs.
- Create IIS website named "ReceptionApp"
	+ App Pool "ReceptionApp"
		- Give permission to appPool on folders (`IIS AppPool\ReceptionApp`)
			+ C:\inetpub\wwwroot\ReceptionApp
			+ C:\Fortune
				- Already access via "Users"
			+ D:\Acomba\9500-0527 Québec inc NEWCO
				- Already access via group "IIS_IUSRS"
		- Set to NoManagedCode
		- Set to "Enable 32-bit Applications"=true
- Check databases
	+ Create "Nexrun_Logistics" if needed.
- Configure COM permissions on "CPrint Ticket Wow Services".
	- Component Services > Computer > DCOM Config > {AA0B85DA-FDDF-4272-8D1D-FF9B966D75B0} > Properties
		+ Security
			- Launch and Activation Permissions > IIS AppPool\ReceptionApp > LocalLaunch=Allow, LocalActivation=Allow
			- Access Permissions > Customize > IIS AppPool\ReceptionApp > LocalAccess=Allow
- Printers
	+ Report printer: 
		- Name: `Brother MFC-L2710DW`
		- Size: 8.5x11, aka letter
		- IP: 10.0.100.199
	+ Label printer: Zebra ZD421
		- Name: `Zebra Drummondville Atelier`
		- Label size: 4x2 inches
		- IP: 10.0.101.79, port 9100


## Deploy (64-bit)
- Deploying as a 64-bit application is mostly the same, except that the target runtime is x64 when publishing from Visual Studio.
- You won't need to configure COM permissions on "CPrint Ticket Wow Services" (since it's not used in 64-bit).
- Instead, you will need to configure the Acomba SDK COM Server to:
	+ Use the default DLL Surrogate
		- You can use the `AcombaDllSurrogate` csproj to create the necessary registry keys/values.
	+ Configure COM permissions on the AppID for your IIS AppPool.
		- If you used the `AcombaDllSurrogate` csproj, the Name in DCOMCNFG/`Component Services > DCOM` will be `Acomba SDK`.



## Hot reloading
I noticed when debugging Razor Pages that hot reloading wasn't working.
It turns out to be related to running the project in 32-bit.
It works when targetting 64-bit.


## Using the 32-bit Acomba SDK 
* Note: using the SDK only requires a reference to AcoSDK.dll (ie. the other DLLs, eg. `AcoX{01xx}.dll`, don't need to be referenced).
- Using the Acomba SDK (32-bit COM library) requires this project to run as a 32-bit process.
- Running as a 32-bit process introduces a few issues, such as breaking printing & hot-reloading.
- I've been looking for ways to avoid running as 32-bit as much as possible, thinking perhaps that we should use a separate process for interacting with Acomba's SDK.
- Recently, I've found that the COM system supports running a COM server in its own process & supports marshaling calls between 32 and 64-bit processes, which would enable us to run the dotnet project in 64-bit.
