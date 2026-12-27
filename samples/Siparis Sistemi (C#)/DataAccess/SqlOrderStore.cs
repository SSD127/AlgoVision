using System.Data.Common;
using Shop.Core;

namespace Shop.DataAccess;

public class SqlOrderStore : IOrderStore
{
    private readonly DbConnection _connection;

    public SqlOrderStore(DbConnection connection) => _connection = connection;

    public Order? Find(int id)
    {
        using var command = _connection.CreateCommand();
        command.CommandText = "SELECT Id, Customer, Total FROM Orders WHERE Id = @id";
        using var reader = command.ExecuteReader();
        return reader.Read() ? new Order { Id = reader.GetInt32(0), Customer = reader.GetString(1), Total = reader.GetDecimal(2) } : null;
    }

    // Kusur: kullanıcı girdisi sorguya eklenerek SQL enjeksiyonuna açık bırakıldı.
    public int CountByCustomer(string customer)
    {
        using var command = _connection.CreateCommand();
        command.CommandText = "SELECT COUNT(*) FROM Orders WHERE Customer = '" + customer + "'";
        return (int)command.ExecuteScalar()!;
    }

    public void Save(Order order)
    {
        using var command = _connection.CreateCommand();
        command.CommandText = "UPDATE Orders SET Total = @total WHERE Id = @id";
        command.ExecuteNonQuery();
    }
}
