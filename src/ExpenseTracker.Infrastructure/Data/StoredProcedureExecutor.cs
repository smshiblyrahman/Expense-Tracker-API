using System.Data;
using Dapper;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;

namespace ExpenseTracker.Infrastructure.Data;

public interface IStoredProcedureExecutor
{
    Task<IEnumerable<T>> QueryAsync<T>(string procedureName, object? parameters = null);
    Task<T?> QueryFirstOrDefaultAsync<T>(string procedureName, object? parameters = null);
    Task<int> ExecuteAsync(string procedureName, object? parameters = null);
    Task<(IEnumerable<T1>, IEnumerable<T2>)> QueryMultipleAsync<T1, T2>(string procedureName, object? parameters = null);
    Task<(IEnumerable<T1>, IEnumerable<T2>, IEnumerable<T3>)> QueryMultipleAsync<T1, T2, T3>(string procedureName, object? parameters = null);
    Task<SqlMapper.GridReader> QueryMultipleAsync(string procedureName, object? parameters = null);
}

public class StoredProcedureExecutor : IStoredProcedureExecutor
{
    private readonly string _connectionString;

    public StoredProcedureExecutor(IConfiguration configuration)
    {
        _connectionString = configuration.GetConnectionString("DefaultConnection") 
            ?? throw new ArgumentNullException("Connection string not found");
    }

    private async Task<SqlConnection> CreateConnectionAsync()
    {
        var connection = new SqlConnection(_connectionString);
        await connection.OpenAsync();
        return connection;
    }

    public async Task<IEnumerable<T>> QueryAsync<T>(string procedureName, object? parameters = null)
    {
        using var connection = await CreateConnectionAsync();
        return await connection.QueryAsync<T>(
            procedureName,
            parameters,
            commandType: CommandType.StoredProcedure,
            commandTimeout: 60
        );
    }

    public async Task<T?> QueryFirstOrDefaultAsync<T>(string procedureName, object? parameters = null)
    {
        using var connection = await CreateConnectionAsync();
        return await connection.QueryFirstOrDefaultAsync<T>(
            procedureName,
            parameters,
            commandType: CommandType.StoredProcedure,
            commandTimeout: 60
        );
    }

    public async Task<int> ExecuteAsync(string procedureName, object? parameters = null)
    {
        using var connection = await CreateConnectionAsync();
        return await connection.ExecuteAsync(
            procedureName,
            parameters,
            commandType: CommandType.StoredProcedure,
            commandTimeout: 60
        );
    }

    public async Task<(IEnumerable<T1>, IEnumerable<T2>)> QueryMultipleAsync<T1, T2>(
        string procedureName, object? parameters = null)
    {
        using var connection = await CreateConnectionAsync();
        using var multi = await connection.QueryMultipleAsync(
            procedureName,
            parameters,
            commandType: CommandType.StoredProcedure,
            commandTimeout: 60
        );

        var result1 = await multi.ReadAsync<T1>();
        var result2 = await multi.ReadAsync<T2>();

        return (result1, result2);
    }

    public async Task<(IEnumerable<T1>, IEnumerable<T2>, IEnumerable<T3>)> QueryMultipleAsync<T1, T2, T3>(
        string procedureName, object? parameters = null)
    {
        using var connection = await CreateConnectionAsync();
        using var multi = await connection.QueryMultipleAsync(
            procedureName,
            parameters,
            commandType: CommandType.StoredProcedure,
            commandTimeout: 60
        );

        var result1 = await multi.ReadAsync<T1>();
        var result2 = await multi.ReadAsync<T2>();
        var result3 = await multi.ReadAsync<T3>();

        return (result1, result2, result3);
    }

    public async Task<SqlMapper.GridReader> QueryMultipleAsync(string procedureName, object? parameters = null)
    {
        var connection = await CreateConnectionAsync();
        return await connection.QueryMultipleAsync(
            procedureName,
            parameters,
            commandType: CommandType.StoredProcedure,
            commandTimeout: 60
        );
    }
}
