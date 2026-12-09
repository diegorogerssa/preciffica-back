using Domain.Contracts.CashFlow;
using Domain.Entities;
using Domain.Results;
using Domain.Services;
using Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace Application.Handlers.CashFlow;

internal static class CashFlowValidationHelper
{
    public static readonly string[] MonthNames =
    [
        "Janeiro", "Fevereiro", "Março", "Abril", "Maio", "Junho",
        "Julho", "Agosto", "Setembro", "Outubro", "Novembro", "Dezembro"
    ];

    public static string? NormalizeType(string? rawType)
    {
        if (string.IsNullOrWhiteSpace(rawType)) return null;
        var norm = rawType.Trim().ToLowerInvariant();
        return norm switch
        {
            "entrada" => "Entrada",
            "saida" or "saída" => "Saida",
            _ => null
        };
    }
}

public class GetCashFlowEntriesHandler
{
    private readonly DataContext _context;
    private readonly ICurrentUserService _currentUser;

    public GetCashFlowEntriesHandler(DataContext context, ICurrentUserService currentUser)
    {
        _context = context;
        _currentUser = currentUser;
    }

    public async Task<ResultsData<List<CashFlowEntryDto>>> Handle(
        int? year,
        int? month,
        string? type,
        string? search,
        CancellationToken cancellationToken)
    {
        var ownerId = _currentUser.AccountId;
        var query = _context.CashFlowEntries
            .AsNoTracking()
            .Where(c => c.OwnerId == ownerId);

        if (year.HasValue && year.Value > 0)
            query = query.Where(c => c.Date.Year == year.Value);

        if (month.HasValue && month.Value is >= 1 and <= 12)
            query = query.Where(c => c.Date.Month == month.Value);

        var normalizedType = CashFlowValidationHelper.NormalizeType(type);
        if (normalizedType != null)
            query = query.Where(c => c.Type == normalizedType);

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim().ToLowerInvariant();
            query = query.Where(c =>
                c.Description.ToLower().Contains(term)
                || (c.Category != null && c.Category.ToLower().Contains(term)));
        }

        var items = await query
            .OrderByDescending(c => c.Date)
            .ThenByDescending(c => c.Id)
            .Select(c => new CashFlowEntryDto
            {
                Id = c.Id,
                Date = c.Date,
                Description = c.Description,
                Type = c.Type,
                Amount = c.Amount,
                Category = c.Category,
                OrderId = c.OrderId,
                Source = c.Source,
                CreatedAt = c.CreatedAt
            })
            .ToListAsync(cancellationToken);

        return ResultsData<List<CashFlowEntryDto>>.Success(items);
    }
}

public class GetCashFlowSummaryHandler
{
    private readonly DataContext _context;
    private readonly ICurrentUserService _currentUser;

    public GetCashFlowSummaryHandler(DataContext context, ICurrentUserService currentUser)
    {
        _context = context;
        _currentUser = currentUser;
    }

    public async Task<ResultsData<CashFlowSummaryDto>> Handle(int? year, CancellationToken cancellationToken)
    {
        var targetYear = year is > 0 ? year.Value : DateTime.UtcNow.Year;
        var ownerId = _currentUser.AccountId;

        var entries = await _context.CashFlowEntries
            .AsNoTracking()
            .Where(c => c.OwnerId == ownerId && c.Date.Year == targetYear)
            .Select(c => new { c.Date.Month, c.Type, c.Amount })
            .ToListAsync(cancellationToken);

        var months = new List<CashFlowMonthSummaryDto>(12);
        for (int m = 1; m <= 12; m++)
        {
            var income = Math.Round(entries.Where(e => e.Month == m && e.Type == "Entrada").Sum(e => e.Amount), 2);
            var expense = Math.Round(entries.Where(e => e.Month == m && e.Type == "Saida").Sum(e => e.Amount), 2);
            months.Add(new CashFlowMonthSummaryDto
            {
                Month = m,
                MonthName = CashFlowValidationHelper.MonthNames[m - 1],
                Income = income,
                Expense = expense,
                Balance = Math.Round(income - expense, 2)
            });
        }

        var totalIncome = Math.Round(months.Sum(m => m.Income), 2);
        var totalExpense = Math.Round(months.Sum(m => m.Expense), 2);

        return ResultsData<CashFlowSummaryDto>.Success(new CashFlowSummaryDto
        {
            Year = targetYear,
            Months = months,
            TotalIncome = totalIncome,
            TotalExpense = totalExpense,
            TotalBalance = Math.Round(totalIncome - totalExpense, 2)
        });
    }
}

public class CreateCashFlowEntryHandler
{
    private readonly DataContext _context;
    private readonly ICurrentUserService _currentUser;

    public CreateCashFlowEntryHandler(DataContext context, ICurrentUserService currentUser)
    {
        _context = context;
        _currentUser = currentUser;
    }

    public async Task<ResultsData<int>> Handle(SaveCashFlowEntryRequest request, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.Description))
            return ResultsData<int>.Error("A descrição do lançamento é obrigatória.");
        if (request.Amount <= 0m || request.Amount > 10_000_000m)
            return ResultsData<int>.Error("O valor do lançamento deve estar entre R$ 0,01 e R$ 10.000.000,00.");

        var normalizedType = CashFlowValidationHelper.NormalizeType(request.Type);
        if (normalizedType == null)
            return ResultsData<int>.Error("Tipo inválido. Utilize Entrada ou Saida.");

        var ownerId = _currentUser.AccountId;
        if (request.OrderId.HasValue)
        {
            var orderOwned = await _context.Orders
                .AsNoTracking()
                .AnyAsync(o => o.Id == request.OrderId.Value && o.OwnerId == ownerId, cancellationToken);
            if (!orderOwned)
                return ResultsData<int>.Error("Pedido vinculado não encontrado.");
        }

        var entry = new CashFlowEntry
        {
            OwnerId = ownerId,
            Date = request.Date == default ? DateTime.UtcNow : request.Date,
            Description = request.Description.Trim(),
            Type = normalizedType,
            Amount = Math.Round(request.Amount, 2),
            Category = string.IsNullOrWhiteSpace(request.Category) ? null : request.Category.Trim(),
            OrderId = request.OrderId,
            Source = "Manual",
            CreatedAt = DateTime.UtcNow
        };

        _context.CashFlowEntries.Add(entry);
        await _context.SaveChangesAsync(cancellationToken);
        return ResultsData<int>.Success(entry.Id);
    }
}

public class UpdateCashFlowEntryHandler
{
    private readonly DataContext _context;
    private readonly ICurrentUserService _currentUser;

    public UpdateCashFlowEntryHandler(DataContext context, ICurrentUserService currentUser)
    {
        _context = context;
        _currentUser = currentUser;
    }

    public async Task<ResultsData<bool>> Handle(int id, SaveCashFlowEntryRequest request, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.Description))
            return ResultsData<bool>.Error("A descrição do lançamento é obrigatória.");
        if (request.Amount <= 0m || request.Amount > 10_000_000m)
            return ResultsData<bool>.Error("O valor do lançamento deve estar entre R$ 0,01 e R$ 10.000.000,00.");

        var normalizedType = CashFlowValidationHelper.NormalizeType(request.Type);
        if (normalizedType == null)
            return ResultsData<bool>.Error("Tipo inválido. Utilize Entrada ou Saida.");

        var ownerId = _currentUser.AccountId;
        var existing = await _context.CashFlowEntries
            .FirstOrDefaultAsync(c => c.Id == id && c.OwnerId == ownerId, cancellationToken);
        if (existing == null)
            return ResultsData<bool>.Error("Lançamento não encontrado.");

        if (string.Equals(existing.Source, "Pedido", StringComparison.OrdinalIgnoreCase))
            return ResultsData<bool>.Error("Lançamentos automáticos de pedidos são gerenciados diretamente pelo pedido.");

        if (request.OrderId.HasValue)
        {
            var orderOwned = await _context.Orders
                .AsNoTracking()
                .AnyAsync(o => o.Id == request.OrderId.Value && o.OwnerId == ownerId, cancellationToken);
            if (!orderOwned)
                return ResultsData<bool>.Error("Pedido vinculado não encontrado.");
        }

        existing.Date = request.Date == default ? existing.Date : request.Date;
        existing.Description = request.Description.Trim();
        existing.Type = normalizedType;
        existing.Amount = Math.Round(request.Amount, 2);
        existing.Category = string.IsNullOrWhiteSpace(request.Category) ? null : request.Category.Trim();
        existing.OrderId = request.OrderId;

        await _context.SaveChangesAsync(cancellationToken);
        return ResultsData<bool>.Success(true);
    }
}

public class DeleteCashFlowEntryHandler
{
    private readonly DataContext _context;
    private readonly ICurrentUserService _currentUser;

    public DeleteCashFlowEntryHandler(DataContext context, ICurrentUserService currentUser)
    {
        _context = context;
        _currentUser = currentUser;
    }

    public async Task<ResultsData<bool>> Handle(int id, CancellationToken cancellationToken)
    {
        var ownerId = _currentUser.AccountId;
        var existing = await _context.CashFlowEntries
            .FirstOrDefaultAsync(c => c.Id == id && c.OwnerId == ownerId, cancellationToken);
        if (existing == null)
            return ResultsData<bool>.Error("Lançamento não encontrado.");

        if (string.Equals(existing.Source, "Pedido", StringComparison.OrdinalIgnoreCase))
            return ResultsData<bool>.Error("Lançamentos automáticos de pedidos não podem ser excluídos manualmente.");

        _context.CashFlowEntries.Remove(existing);
        await _context.SaveChangesAsync(cancellationToken);
        return ResultsData<bool>.Success(true);
    }
}

public class BulkImportCashFlowHandler
{
    private readonly DataContext _context;
    private readonly ICurrentUserService _currentUser;

    public BulkImportCashFlowHandler(DataContext context, ICurrentUserService currentUser)
    {
        _context = context;
        _currentUser = currentUser;
    }

    public async Task<ResultsData<CashFlowBulkImportResultDto>> Handle(
        BulkImportCashFlowRequest request,
        CancellationToken cancellationToken)
    {
        var ownerId = _currentUser.AccountId;
        var entries = request?.Entries ?? new List<BulkImportCashFlowItemRequest>();
        var createdAt = DateTime.UtcNow;
        var importedCount = 0;

        foreach (var item in entries)
        {
            if (string.IsNullOrWhiteSpace(item.Description)) continue;
            if (item.Amount <= 0m || item.Amount > 10_000_000m) continue;
            var normalizedType = CashFlowValidationHelper.NormalizeType(item.Type);
            if (normalizedType == null) continue;

            _context.CashFlowEntries.Add(new CashFlowEntry
            {
                OwnerId = ownerId,
                Date = item.Date == default ? createdAt : item.Date,
                Description = item.Description.Trim(),
                Type = normalizedType,
                Amount = Math.Round(item.Amount, 2),
                Category = string.IsNullOrWhiteSpace(item.Category) ? "Importação" : item.Category.Trim(),
                Source = "Importacao",
                CreatedAt = createdAt
            });
            importedCount++;
        }

        if (importedCount > 0)
        {
            await _context.SaveChangesAsync(cancellationToken);
        }

        return new ResultsData<CashFlowBulkImportResultDto>(
            new CashFlowBulkImportResultDto { ImportedCount = importedCount },
            true,
            $"{importedCount} lançamento(s) importado(s) para o fluxo de caixa.");
    }
}
