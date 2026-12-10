using daily_planner.Models;
using Npgsql;

namespace daily_planner.Data;

public sealed class UserRepository(NpgsqlDataSource dataSource)
{
    public async Task<bool> IsAdminAsync(int id, CancellationToken cancellationToken)
    {
        await using var command = dataSource.CreateCommand("SELECT is_admin FROM users WHERE id = @id");
        command.Parameters.AddWithValue("id", id);
        return await command.ExecuteScalarAsync(cancellationToken) is true;
    }

    public async Task<AppUser?> GetByEmailAsync(string email, CancellationToken cancellationToken = default)
    {
        await using var command = dataSource.CreateCommand(
            "SELECT id, name, email, password_hash, security_stamp FROM users WHERE email = @email");
        command.Parameters.AddWithValue("email", email.Trim().ToLowerInvariant());
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        return await reader.ReadAsync(cancellationToken) ? ReadUser(reader) : null;
    }

    public async Task<AppUser?> GetByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        await using var command = dataSource.CreateCommand(
            "SELECT id, name, email, password_hash, security_stamp FROM users WHERE id = @id");
        command.Parameters.AddWithValue("id", id);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        return await reader.ReadAsync(cancellationToken) ? ReadUser(reader) : null;
    }

    public async Task<int> CreateAsync(AppUser user, CancellationToken cancellationToken = default)
    {
        await using var command = dataSource.CreateCommand(
            "INSERT INTO users (name, email, password_hash) VALUES (@name, @email, @hash) RETURNING id");
        command.Parameters.AddWithValue("name", user.Name.Trim());
        command.Parameters.AddWithValue("email", user.Email.Trim().ToLowerInvariant());
        command.Parameters.AddWithValue("hash", user.PasswordHash);
        return Convert.ToInt32(await command.ExecuteScalarAsync(cancellationToken));
    }

    public async Task<bool> UpdatePasswordAsync(int id, string hash, CancellationToken cancellationToken = default)
    {
        await using var command = dataSource.CreateCommand(
            "UPDATE users SET password_hash = @hash, security_stamp = gen_random_uuid() WHERE id = @id");
        command.Parameters.AddWithValue("hash", hash);
        command.Parameters.AddWithValue("id", id);
        return await command.ExecuteNonQueryAsync(cancellationToken) == 1;
    }

    public async Task<bool> UpdateProfileAsync(int id, string name, string email, CancellationToken cancellationToken)
    {
        const string sql = """
            UPDATE users
            SET name = @name,
                email = @email,
                security_stamp = CASE WHEN name <> @name OR email <> @email
                    THEN gen_random_uuid() ELSE security_stamp END
            WHERE id = @id
            """;
        await using var command = dataSource.CreateCommand(sql);
        command.Parameters.AddWithValue("id", id);
        command.Parameters.AddWithValue("name", name.Trim());
        command.Parameters.AddWithValue("email", email.Trim().ToLowerInvariant());
        return await command.ExecuteNonQueryAsync(cancellationToken) == 1;
    }

    private static AppUser ReadUser(NpgsqlDataReader reader) => new()
    {
        Id = reader.GetInt32(0),
        Name = reader.GetString(1),
        Email = reader.GetString(2),
        PasswordHash = reader.GetString(3),
        SecurityStamp = reader.GetGuid(4)
    };
}
