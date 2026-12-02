using Domain.Contracts.Clients;
using Domain.Entities;
using Domain.Repository;
using Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Repository;

public class ClientRepository : IClientRepository
{
    private readonly DataContext _context;

    public ClientRepository(DataContext context)
    {
        _context = context;
    }

    public async Task<List<ClientDto>> GetAllClients(CancellationToken cancellationToken)
    {
        return await _context.Users
            .Include(u => u.Address)
            .Where(u => !u.IsAdmin)
            .Select(u => new ClientDto
            {
                Id = u.Id,
                Name = u.Name,
                Email = u.Address != null && !string.IsNullOrEmpty(u.Address.Phone) ? u.Address.Phone : "email@example.com",
                Phone = u.Address != null && !string.IsNullOrEmpty(u.Address.Phone) ? u.Address.Phone : "",
                Location = u.Address != null ? $"{u.Address.District}, {u.Address.City}" : "",
                RegistrationYear = 2024
            })
            .ToListAsync(cancellationToken);
    }

    public async Task<int> CreateClient(User client, CancellationToken cancellationToken)
    {
        _context.Users.Add(client);
        await _context.SaveChangesAsync(cancellationToken);
        return client.Id;
    }

    public async Task<bool> UpdateClient(User client, CancellationToken cancellationToken)
    {
        var existing = await _context.Users.FindAsync(new object[] { client.Id }, cancellationToken);
        if (existing == null) return false;

        existing.Name = client.Name;
        existing.Nickname = client.Nickname;

        await _context.SaveChangesAsync(cancellationToken);
        return true;
    }

    public async Task<bool> DeleteClient(int id, CancellationToken cancellationToken)
    {
        var client = await _context.Users.FindAsync(new object[] { id }, cancellationToken);
        if (client == null) return false;

        _context.Users.Remove(client);
        await _context.SaveChangesAsync(cancellationToken);
        return true;
    }
}
