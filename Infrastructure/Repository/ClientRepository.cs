using Domain.Contracts.Clients;
using Domain.Entities;
using Domain.Repository;
using Domain.Services;
using Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Repository;

public class ClientRepository : IClientRepository
{
    private readonly DataContext _context;
    private readonly ICurrentUserService _currentUser;

    public ClientRepository(DataContext context, ICurrentUserService currentUser)
    {
        _context = context;
        _currentUser = currentUser;
    }

    public async Task<List<ClientDto>> GetAllClients(CancellationToken cancellationToken)
    {
        var ownerId = _currentUser.AccountId;
        var users = await _context.Users
            .Include(u => u.Address)
            .Where(u => u.OwnerId == ownerId && !u.IsAdmin)
            .OrderBy(u => u.Name)
            .ToListAsync(cancellationToken);

        return users.Select(MapToDto).ToList();
    }

    public async Task<ClientDto?> GetClientById(int id, CancellationToken cancellationToken)
    {
        var ownerId = _currentUser.AccountId;
        var user = await _context.Users
            .Include(u => u.Address)
            .FirstOrDefaultAsync(u => u.Id == id && u.OwnerId == ownerId && !u.IsAdmin, cancellationToken);

        return user == null ? null : MapToDto(user);
    }

    public async Task<int> CreateClient(User client, CancellationToken cancellationToken)
    {
        client.OwnerId = _currentUser.AccountId;
        _context.Users.Add(client);
        await _context.SaveChangesAsync(cancellationToken);
        return client.Id;
    }

    public async Task<bool> UpdateClient(User client, CancellationToken cancellationToken)
    {
        var ownerId = _currentUser.AccountId;
        var existing = await _context.Users
            .FirstOrDefaultAsync(u => u.Id == client.Id && u.OwnerId == ownerId, cancellationToken);
        if (existing == null) return false;

        existing.Name = client.Name;
        existing.Email = client.Email;
        existing.Phone = client.Phone;
        existing.Location = client.Location;

        await _context.SaveChangesAsync(cancellationToken);
        return true;
    }

    public async Task<bool> DeleteClient(int id, CancellationToken cancellationToken)
    {
        var ownerId = _currentUser.AccountId;
        var client = await _context.Users
            .FirstOrDefaultAsync(u => u.Id == id && u.OwnerId == ownerId, cancellationToken);
        if (client == null) return false;

        _context.Users.Remove(client);
        await _context.SaveChangesAsync(cancellationToken);
        return true;
    }

    public async Task<bool> HasOrders(int clientId, CancellationToken cancellationToken)
    {
        var ownerId = _currentUser.AccountId;
        return await _context.Orders
            .AnyAsync(o => o.UserId == clientId && o.OwnerId == ownerId, cancellationToken);
    }

    public async Task<int> CountLinkedOrders(int clientId, CancellationToken cancellationToken)
    {
        var ownerId = _currentUser.AccountId;
        return await _context.Orders
            .AsNoTracking()
            .CountAsync(o => o.UserId == clientId && o.OwnerId == ownerId, cancellationToken);
    }

    private static ClientDto MapToDto(User u)
    {
        var fallbackLocation = u.Address != null
            ? string.Join(", ", new[] { u.Address.District, u.Address.City }.Where(s => !string.IsNullOrWhiteSpace(s)))
            : string.Empty;

        return new ClientDto
        {
            Id = u.Id,
            Name = u.Name,
            Email = !string.IsNullOrWhiteSpace(u.Email) ? u.Email : string.Empty,
            Phone = !string.IsNullOrWhiteSpace(u.Phone) ? u.Phone : (u.Address?.Phone ?? string.Empty),
            Location = !string.IsNullOrWhiteSpace(u.Location) ? u.Location : fallbackLocation,
            RegistrationYear = u.CreatedAt.Year > 1 ? u.CreatedAt.Year : DateTime.UtcNow.Year
        };
    }
}
