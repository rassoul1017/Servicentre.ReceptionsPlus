using Microsoft.EntityFrameworkCore;
using Servicentre.Database;

namespace Servicentre.ReceptionsPlus.App.Services;

public class UserService {
    private readonly ILogger<UserService> _logger;
    private readonly ServicentreContext _servicentreContext;

    public UserService(
        ServicentreContext servicentreContext,
        ILogger<UserService> logger
        ) {
        _logger = logger;
        _servicentreContext = servicentreContext;
    }

    public async Task<Usager> GetUserByUsername(string username) 
        => await _servicentreContext.Usagers.FirstOrDefaultAsync(x => x.NomDeCode == username);
}