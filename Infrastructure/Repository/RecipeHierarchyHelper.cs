using Domain.Contracts.Recipes;
using Domain.Entities;

namespace Infrastructure.Repository;

internal static class RecipeHierarchyHelper
{
    /// <summary>
    /// Checks whether adding an edge parentRecipeId -> candidateSubRecipeId would create a cycle
    /// in the existing recipe dependency graph.
    /// </summary>
    public static bool WouldCreateCycle(
        int parentRecipeId,
        int candidateSubRecipeId,
        IReadOnlyDictionary<int, List<int>> childrenByParent)
    {
        if (parentRecipeId == candidateSubRecipeId)
            return true;

        var visited = new HashSet<int>();
        var queue = new Queue<int>();
        queue.Enqueue(candidateSubRecipeId);

        while (queue.Count > 0)
        {
            var current = queue.Dequeue();
            if (current == parentRecipeId)
                return true;

            if (!visited.Add(current))
                continue;

            if (childrenByParent.TryGetValue(current, out var children))
            {
                foreach (var childId in children)
                {
                    if (!visited.Contains(childId))
                        queue.Enqueue(childId);
                }
            }
        }

        return false;
    }

    /// <summary>
    /// Returns all ancestor recipe IDs affected by changes to seedRecipeIds,
    /// ordered bottom-up (dependencies before dependents) so cascade recalculation is exact.
    /// </summary>
    public static List<int> GetAffectedRecipesBottomUp(
        IEnumerable<int> seedRecipeIds,
        IReadOnlyList<(int ParentId, int ChildId)> edges)
    {
        var parentsByChild = new Dictionary<int, List<int>>();
        var childrenByParent = new Dictionary<int, List<int>>();

        foreach (var (parentId, childId) in edges)
        {
            if (!parentsByChild.TryGetValue(childId, out var parents))
            {
                parents = new List<int>();
                parentsByChild[childId] = parents;
            }
            parents.Add(parentId);

            if (!childrenByParent.TryGetValue(parentId, out var children))
            {
                children = new List<int>();
                childrenByParent[parentId] = children;
            }
            children.Add(childId);
        }

        var affected = new HashSet<int>();
        var queue = new Queue<int>();
        foreach (var id in seedRecipeIds)
        {
            if (affected.Add(id))
                queue.Enqueue(id);
        }

        while (queue.Count > 0)
        {
            var current = queue.Dequeue();
            if (parentsByChild.TryGetValue(current, out var parents))
            {
                foreach (var parentId in parents)
                {
                    if (affected.Add(parentId))
                        queue.Enqueue(parentId);
                }
            }
        }

        // Topological sort (Kahn's algorithm) restricted to `affected`
        var inDegree = affected.ToDictionary(id => id, _ => 0);
        foreach (var parentId in affected)
        {
            if (!childrenByParent.TryGetValue(parentId, out var children)) continue;
            foreach (var childId in children)
            {
                if (affected.Contains(childId))
                {
                    inDegree[parentId]++;
                }
            }
        }

        var topoQueue = new Queue<int>(inDegree.Where(kv => kv.Value == 0).Select(kv => kv.Key));
        var ordered = new List<int>(affected.Count);
        var seen = new HashSet<int>();

        while (topoQueue.Count > 0)
        {
            var id = topoQueue.Dequeue();
            if (!seen.Add(id)) continue;
            ordered.Add(id);

            if (parentsByChild.TryGetValue(id, out var parents))
            {
                foreach (var parentId in parents)
                {
                    if (!affected.Contains(parentId)) continue;
                    inDegree[parentId]--;
                    if (inDegree[parentId] <= 0)
                        topoQueue.Enqueue(parentId);
                }
            }
        }

        // Append any remaining nodes defensively (should not occur when cycles are blocked)
        foreach (var id in affected)
        {
            if (seen.Add(id))
                ordered.Add(id);
        }

        return ordered;
    }

    /// <summary>
    /// Recursively explodes all direct ingredients and nested sub-recipes (multiplying factors)
    /// into a consolidated list of base ingredients.
    /// </summary>
    public static List<ExplodedIngredientDto> ExplodeIngredients(
        int rootRecipeId,
        IReadOnlyDictionary<int, Recipe> recipesById)
    {
        var totalsByProduct = new Dictionary<int, (string Name, string Unit, decimal Qty, decimal Cost)>();

        void Walk(int recipeId, decimal factor, HashSet<int> path)
        {
            if (factor <= 0m || !recipesById.TryGetValue(recipeId, out var recipe))
                return;

            if (!path.Add(recipeId))
                return;

            foreach (var rp in recipe.RecipeProducts)
            {
                if (rp.Quantity <= 0m || rp.Product == null) continue;
                var scaledQty = rp.Quantity * factor;
                var unitCost = rp.Product.PackageQuantity > 0
                    ? (rp.Product.Price / rp.Product.PackageQuantity) * scaledQty
                    : 0m;

                if (totalsByProduct.TryGetValue(rp.ProductId, out var acc))
                {
                    totalsByProduct[rp.ProductId] = (acc.Name, acc.Unit, acc.Qty + scaledQty, acc.Cost + unitCost);
                }
                else
                {
                    totalsByProduct[rp.ProductId] = (rp.Product.Name, rp.Product.Unit ?? "g", scaledQty, unitCost);
                }
            }

            foreach (var sub in recipe.SubRecipes.OrderBy(s => s.SortOrder))
            {
                if (sub.Factor <= 0m) continue;
                Walk(sub.SubRecipeId, factor * sub.Factor, path);
            }

            path.Remove(recipeId);
        }

        Walk(rootRecipeId, 1m, new HashSet<int>());

        return totalsByProduct
            .OrderBy(kv => kv.Value.Name, StringComparer.OrdinalIgnoreCase)
            .Select(kv => new ExplodedIngredientDto
            {
                ProductId = kv.Key,
                ProductName = kv.Value.Name,
                Unit = kv.Value.Unit,
                TotalQuantity = Math.Round(kv.Value.Qty, 2),
                TotalCost = Math.Round(kv.Value.Cost, 2)
            })
            .ToList();
    }
}
