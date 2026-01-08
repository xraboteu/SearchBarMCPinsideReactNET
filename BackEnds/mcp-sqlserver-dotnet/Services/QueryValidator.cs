using System.Text.RegularExpressions;

namespace Mcp.SqlServer.Services;

public class QueryValidator
{
    private static readonly string[] ForbiddenTokens = new[]
    {
        "INSERT", "UPDATE", "DELETE", "MERGE", "DROP", "ALTER", "CREATE",
        "EXEC", "EXECUTE", "SP_", "XP_", "TRUNCATE", "BACKUP", "RESTORE"
    };

    public ValidationResult Validate(string sql)
    {
        if (string.IsNullOrWhiteSpace(sql))
        {
            return ValidationResult.Fail("La requête SQL ne peut pas être vide");
        }

        var trimmed = sql.Trim();

        // 1. Vérifier que c'est un SELECT
        if (!trimmed.StartsWith("SELECT", StringComparison.OrdinalIgnoreCase))
        {
            return ValidationResult.Fail("Seules les requêtes SELECT sont autorisées");
        }

        // 2. Interdire les caractères dangereux
        if (trimmed.Contains(';'))
        {
            return ValidationResult.Fail("Le caractère ';' est interdit");
        }

        if (trimmed.Contains("--") || trimmed.Contains("/*") || trimmed.Contains("*/"))
        {
            return ValidationResult.Fail("Les commentaires sont interdits");
        }

        // 3. Interdire les tokens dangereux (case-insensitive)
        var upperSql = trimmed.ToUpperInvariant();
        foreach (var token in ForbiddenTokens)
        {
            if (upperSql.Contains(token))
            {
                return ValidationResult.Fail($"Le token '{token}' est interdit");
            }
        }

        // 4. Vérifier la présence de paramètres (@) - obligatoire pour les requêtes utilisateur
        // Note: getSchema utilise une requête interne sans paramètres, mais /tools/query doit utiliser des paramètres
        if (!trimmed.Contains('@'))
        {
            return ValidationResult.Fail("La requête doit utiliser des paramètres (@paramName)");
        }

        // 5. Ajouter TOP 200 si absent
        var sqlWithTop = EnforceTopLimit(trimmed);

        return ValidationResult.Success(sqlWithTop);
    }

    private string EnforceTopLimit(string sql)
    {
        var upperSql = sql.ToUpperInvariant();

        // Vérifier si TOP existe déjà
        var topMatch = Regex.Match(upperSql, @"\bTOP\s+(\d+)\b", RegexOptions.IgnoreCase);
        if (topMatch.Success)
        {
            var topValue = int.Parse(topMatch.Groups[1].Value);
            if (topValue <= 200)
            {
                return sql; // Déjà limité à 200 ou moins
            }
            // Remplacer par TOP 200
            return Regex.Replace(sql, @"\bTOP\s+\d+\b", "TOP 200", RegexOptions.IgnoreCase);
        }

        // Ajouter TOP 200 après SELECT
        return Regex.Replace(sql, @"^(\s*SELECT\s+)", "$1TOP 200 ", RegexOptions.IgnoreCase);
    }
}

public class ValidationResult
{
    public bool IsValid { get; private set; }
    public string? Error { get; private set; }
    public string? ValidatedSql { get; private set; }

    public static ValidationResult Success(string validatedSql)
    {
        return new ValidationResult
        {
            IsValid = true,
            ValidatedSql = validatedSql
        };
    }

    public static ValidationResult Fail(string error)
    {
        return new ValidationResult
        {
            IsValid = false,
            Error = error
        };
    }
}
