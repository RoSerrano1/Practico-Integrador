using Microsoft.Data.SqlClient;

namespace PracticoIntegrador.Datos;

public class AccesoSqlServer : IAccesoDatos
{
private readonly string _csAdmin =
    "Server=localhost,1433;Database=master;User Id=sa;Password=Curso.NET2026;TrustServerCertificate=True";

private readonly string _csPractico =
    "Server=localhost,1433;Database=practico;User Id=sa;Password=Curso.NET2026;TrustServerCertificate=True";
public void CrearEstructura()
{
    Console.WriteLine("\nRF2 SQL Server");

    // =========================
    // 1. CREAR BASE SI NO EXISTE
    // =========================
    using (var conn = new SqlConnection(_csAdmin))
    {
        conn.Open();

        string sqlDb = """
        IF DB_ID('practico') IS NULL
            CREATE DATABASE practico;
        """;

        using var cmd = new SqlCommand(sqlDb, conn);
        cmd.ExecuteNonQuery();
    }

    // =========================
    // 2. CONECTAR A PRACTICO
    // =========================
    using var connPractico = new SqlConnection(_csPractico);
    connPractico.Open();

    Console.WriteLine("Conectado a practico");

    // =========================
    // 3. DROP TABLES
    // =========================
    string dropSql = """
    IF OBJECT_ID('detalle_pedido', 'U') IS NOT NULL DROP TABLE detalle_pedido;
    IF OBJECT_ID('pedidos') IS NOT NULL DROP TABLE pedidos;
    IF OBJECT_ID('productos') IS NOT NULL DROP TABLE productos;
    IF OBJECT_ID('clientes') IS NOT NULL DROP TABLE clientes;
    IF OBJECT_ID('categorias') IS NOT NULL DROP TABLE categorias;
    """;

    using (var cmd = new SqlCommand(dropSql, connPractico))
        cmd.ExecuteNonQuery();

    // =========================
    // 4. CREATE TABLES
    // =========================

    string categorias = """
    CREATE TABLE categorias(
        id INT IDENTITY(1,1) PRIMARY KEY,
        nombre VARCHAR(100) NOT NULL
    );
    """;

    string clientes = """
    CREATE TABLE clientes(
        id INT IDENTITY(1,1) PRIMARY KEY,
        nombre VARCHAR(100),
        email VARCHAR(150)
    );
    """;

    string productos = """
    CREATE TABLE productos(
        id INT IDENTITY(1,1) PRIMARY KEY,
        nombre VARCHAR(150),
        precio DECIMAL(18,2),
        categoria_id INT FOREIGN KEY REFERENCES categorias(id)
    );
    """;

    string pedidos = """
    CREATE TABLE pedidos(
        id INT IDENTITY(1,1) PRIMARY KEY,
        cliente_id INT FOREIGN KEY REFERENCES clientes(id),
        fecha DATETIME
    );
    """;

    string detalle = """
    CREATE TABLE detalle_pedido(
        pedido_id INT,
        producto_id INT,
        cantidad INT,
        precio_unitario DECIMAL(18,2),
        PRIMARY KEY (pedido_id, producto_id),
        FOREIGN KEY (pedido_id) REFERENCES pedidos(id),
        FOREIGN KEY (producto_id) REFERENCES productos(id)
    );
    """;

    using (var cmd = new SqlCommand(categorias, connPractico)) cmd.ExecuteNonQuery();
    using (var cmd = new SqlCommand(clientes, connPractico)) cmd.ExecuteNonQuery();
    using (var cmd = new SqlCommand(productos, connPractico)) cmd.ExecuteNonQuery();
    using (var cmd = new SqlCommand(pedidos, connPractico)) cmd.ExecuteNonQuery();
    using (var cmd = new SqlCommand(detalle, connPractico)) cmd.ExecuteNonQuery();

    Console.WriteLine("Tablas creadas");
}

public void InsertarDatosPrueba()
{
    Console.WriteLine("\nRF3 SQL Server");

    using var conn = new SqlConnection(_csPractico);
    conn.Open();

    using var tx = conn.BeginTransaction();

    try
    {
        // =========================
        // CATEGORIAS
        // =========================
        string catSql = """
        INSERT INTO categorias(nombre)
        VALUES ('Electrónica'), ('Libros'), ('Hogar');
        """;

        new SqlCommand(catSql, conn, tx).ExecuteNonQuery();

        // =========================
        // CLIENTES
        // =========================
        string cliSql = """
        INSERT INTO clientes(nombre,email)
        VALUES ('Juan','juan@mail.com');
        """;

        new SqlCommand(cliSql, conn, tx).ExecuteNonQuery();

        // =========================
        // PRODUCTOS
        // =========================
        string prodSql = """
        INSERT INTO productos(nombre,precio,categoria_id)
        VALUES
        ('Notebook',850000,1),
        ('Mouse',12000,1),
        ('Teclado',35000,1),
        ('Clean Code',28000,2),
        ('Lámpara',15000,3);
        """;

        new SqlCommand(prodSql, conn, tx).ExecuteNonQuery();

        // =========================
        // PEDIDO + ID
        // =========================
        string pedSql = """
        INSERT INTO pedidos(cliente_id,fecha)
        OUTPUT INSERTED.id
        VALUES (1, GETDATE());
        """;

        int pedidoId = (int)new SqlCommand(pedSql, conn, tx).ExecuteScalar();

        // =========================
        // DETALLE
        // =========================
        string detSql = """
        INSERT INTO detalle_pedido
        VALUES
        (@p,1,1,850000),
        (@p,2,2,12000),
        (@p,3,1,35000);
        """;

        var cmd = new SqlCommand(detSql, conn, tx);
        cmd.Parameters.AddWithValue("@p", pedidoId);
        cmd.ExecuteNonQuery();

        tx.Commit();

        Console.WriteLine("Datos insertados (commit)");
    }
    catch (Exception ex)
    {
        tx.Rollback();
        Console.WriteLine("Error: " + ex.Message);
    }
}

public void EjecutarOperaciones()
{
    Console.WriteLine("\nRF4 SQL Server");

    using var conn = new SqlConnection(_csPractico);
    conn.Open();

    using var tx = conn.BeginTransaction();

    int pedidoId = 1;

    // =========================
    // C1
    // =========================
    Console.WriteLine("\n[C1] Productos:");

    string c1 = """
    SELECT p.nombre, p.precio, c.nombre
    FROM productos p
    JOIN categorias c ON p.categoria_id = c.id;
    """;

    using (var cmd = new SqlCommand(c1, conn, tx))
    using (var dr = cmd.ExecuteReader())
    {
        while (dr.Read())
            Console.WriteLine($"{dr[0]} {dr[1]} {dr[2]}");
    }

    // =========================
    // C2
    // =========================
    Console.WriteLine("\n[C2] Pedido:");

    string c2 = """
    SELECT p.nombre, d.cantidad, d.precio_unitario
    FROM detalle_pedido d
    JOIN productos p ON d.producto_id = p.id
    WHERE d.pedido_id = @id;
    """;

    decimal total = 0;

    using (var cmd = new SqlCommand(c2, conn, tx))
    {
        cmd.Parameters.AddWithValue("@id", pedidoId);

        using var dr = cmd.ExecuteReader();

        while (dr.Read())
        {
            decimal sub = Convert.ToDecimal(dr[2]) * Convert.ToInt32(dr[1]);
            total += sub;

            Console.WriteLine($"{dr[0]} x{dr[1]} = {sub}");
        }
    }

    Console.WriteLine("TOTAL: " + total);

    // =========================
    // U1
    // =========================
    Console.WriteLine("\n[U1] Subiendo 10% precios categoría 1...");
    string u1 = """
    UPDATE productos
    SET precio = precio * 1.10
    WHERE categoria_id = 1;
    """;

    new SqlCommand(u1, conn, tx).ExecuteNonQuery();

    // =========================
    // D1
    // =========================
    Console.WriteLine("\n[D1] Borrando línea de detalle...");
    string d1 = """
    DELETE FROM detalle_pedido
    WHERE pedido_id = @p AND producto_id = 2;
    """;

    using (var cmd = new SqlCommand(d1, conn, tx))
    {
        cmd.Parameters.AddWithValue("@p", pedidoId);
        cmd.Parameters.AddWithValue("@prod", 2);

        int filas = cmd.ExecuteNonQuery();

        Console.WriteLine($"Se borraron {filas} filas.");
    }

    tx.Commit();

    Console.WriteLine("OK commit RF4");

}

public void DemostrarRollback()
{
    Console.WriteLine("\nRF5 SQL Server");

    using var conn = new SqlConnection(_csPractico);
    conn.Open();

    int id = 1;
    // =========================
    // VER PRECIO ANTES
    // =========================
    string sqlSelect = """
    SELECT precio
    FROM productos
    WHERE id = @id;
    """;

    decimal antes;

    using (var cmd = new SqlCommand(sqlSelect, conn))
    {
        cmd.Parameters.AddWithValue("@id", id);
        antes = (decimal)cmd.ExecuteScalar();
    }
    Console.WriteLine($"Precio ANTES: {antes}");

    using var tx = conn.BeginTransaction();

    try
    {
        using (var cmd = new SqlCommand(
        "UPDATE productos SET precio = precio + 999999 WHERE id=@id",
        conn, tx))
        {
        cmd.Parameters.AddWithValue("@id", id);
        cmd.ExecuteNonQuery();
        }

        Console.WriteLine("UPDATE aplicado dentro de la transacción");

        throw new Exception("Error simulado para rollback");

        //tx.Commit();
    }
catch
{
    tx.Rollback();
    Console.WriteLine("Excepción capturada -> ROLLBACK");
}

    // =========================
    // VER PRECIO DESPUÉS
    // =========================
    string sqlSelect2 = """
    SELECT precio
    FROM productos
    WHERE id = @id;
    """;

    decimal despues;

    using (var cmd = new SqlCommand(sqlSelect2, conn))
    {
        cmd.Parameters.AddWithValue("@id", id);
        despues = (decimal)cmd.ExecuteScalar();
    }

       Console.WriteLine($"Precio DESPUÉS: {despues}");

    // =========================
    // VALIDACIÓN FINAL
    // =========================
    if (antes == despues)
    {
        Console.WriteLine("OK: el rollback funcionó, el dato NO cambió.");
    }
    else
    {
        Console.WriteLine("ERROR: el rollback NO funcionó.");
    }
}
}