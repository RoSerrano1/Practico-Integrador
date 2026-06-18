using MySqlConnector;

namespace PracticoIntegrador.Datos;

public class AccesoMySql : IAccesoDatos
{
    private readonly string _csAdmin =
        "Server=localhost;Port=3306;Uid=root;Pwd=Curso.NET2026;";

    private readonly string _csPractico =
        "Server=localhost;Port=3306;Database=practico;Uid=root;Pwd=Curso.NET2026;";

public void CrearEstructura()
{
    Console.WriteLine("RF2 MySQL");

    using (var conn = new MySqlConnection(_csAdmin))
    {
        conn.Open();

        string sqlDb = """
        CREATE DATABASE IF NOT EXISTS practico;
        """;

        new MySqlCommand(sqlDb, conn).ExecuteNonQuery();
    }

    using var connPractico = new MySqlConnection(_csPractico);
    connPractico.Open();

    Console.WriteLine("Conectado a practico");

    string dropSql = """
    DROP TABLE IF EXISTS detalle_pedido;
    DROP TABLE IF EXISTS pedidos;
    DROP TABLE IF EXISTS productos;
    DROP TABLE IF EXISTS clientes;
    DROP TABLE IF EXISTS categorias;
    """;

    new MySqlCommand(dropSql, connPractico).ExecuteNonQuery();

    string categorias = """
    CREATE TABLE categorias(
        id INT AUTO_INCREMENT PRIMARY KEY,
        nombre VARCHAR(100) NOT NULL
    );
    """;

    string clientes = """
    CREATE TABLE clientes(
        id INT AUTO_INCREMENT PRIMARY KEY,
        nombre VARCHAR(100),
        email VARCHAR(150)
    );
    """;

    string productos = """
    CREATE TABLE productos(
        id INT AUTO_INCREMENT PRIMARY KEY,
        nombre VARCHAR(150),
        precio DECIMAL(18,2),
        categoria_id INT,
        FOREIGN KEY (categoria_id) REFERENCES categorias(id)
    );
    """;

    string pedidos = """
    CREATE TABLE pedidos(
        id INT AUTO_INCREMENT PRIMARY KEY,
        cliente_id INT,
        fecha DATETIME,
        FOREIGN KEY (cliente_id) REFERENCES clientes(id)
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

    new MySqlCommand(categorias, connPractico).ExecuteNonQuery();
    new MySqlCommand(clientes, connPractico).ExecuteNonQuery();
    new MySqlCommand(productos, connPractico).ExecuteNonQuery();
    new MySqlCommand(pedidos, connPractico).ExecuteNonQuery();
    new MySqlCommand(detalle, connPractico).ExecuteNonQuery();

    Console.WriteLine("Tablas creadas");
}

public void InsertarDatosPrueba()
{
    Console.WriteLine("RF3 MySQL");

    using var conn = new MySqlConnection(_csPractico);
    conn.Open();

    using var tx = conn.BeginTransaction();

    try
    {
        // =====================
        // CATEGORIAS
        // =====================
        new MySqlCommand("""
        INSERT INTO categorias(nombre)
        VALUES ('Electrónica'),('Libros'),('Hogar');
        """, conn, tx).ExecuteNonQuery();

        // =====================
        // CLIENTES
        // =====================
        new MySqlCommand("""
        INSERT INTO clientes(nombre,email)
        VALUES ('Juan','juan@mail.com');
        """, conn, tx).ExecuteNonQuery();

        // =====================
        // PRODUCTOS
        // =====================
        new MySqlCommand("""
        INSERT INTO productos(nombre,precio,categoria_id)
        VALUES
        ('Notebook',850000,1),
        ('Mouse',12000,1),
        ('Teclado',35000,1),
        ('Clean Code',28000,2),
        ('Lámpara',15000,3);
        """, conn, tx).ExecuteNonQuery();

        // =====================
        // PEDIDO + ID
        // =====================
        string sqlPed = """
        INSERT INTO pedidos(cliente_id,fecha)
        VALUES (1,NOW());

        SELECT LAST_INSERT_ID();
        """;

        int pedidoId = Convert.ToInt32(
            new MySqlCommand(sqlPed, conn, tx).ExecuteScalar()
        );

        // =====================
        // DETALLE
        // =====================
        string sqlDet = """
        INSERT INTO detalle_pedido
        VALUES
        (@p,1,1,850000),
        (@p,2,2,12000),
        (@p,3,1,35000);
        """;

        var cmd = new MySqlCommand(sqlDet, conn, tx);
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
    Console.WriteLine("RF4 MySQL");

    using var conn = new MySqlConnection(_csPractico);
    conn.Open();

    using var tx = conn.BeginTransaction();

    int pedidoId = 1;

    // =====================
    // C1
    // =====================
    Console.WriteLine("\n[C1] Productos:");

    string c1 = """
    SELECT p.nombre, p.precio, c.nombre
    FROM productos p
    JOIN categorias c ON p.categoria_id = c.id;
    """;

    using (var cmd = new MySqlCommand(c1, conn, tx))
    using (var dr = cmd.ExecuteReader())
    {
        while (dr.Read())
            Console.WriteLine($"{dr[0]} {dr[1]} {dr[2]}");
    }

    // =====================
    // C2
    // =====================
    Console.WriteLine("\n[C2] Pedido:");

    string c2 = """
    SELECT p.nombre, d.cantidad, d.precio_unitario
    FROM detalle_pedido d
    JOIN productos p ON d.producto_id = p.id
    WHERE d.pedido_id = @id;
    """;

    decimal total = 0;

    using (var cmd = new MySqlCommand(c2, conn, tx))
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

    // =====================
    // U1
    // =====================
    Console.WriteLine("\n[U1] Subiendo 10% precios categoría 1...");
    new MySqlCommand("""
    UPDATE productos
    SET precio = precio * 1.10
    WHERE categoria_id = 1;
    """, conn, tx).ExecuteNonQuery();

    // =====================
    // D1
    // =====================
Console.WriteLine("\n[D1] Borrando línea de detalle...");

string d1 = """
DELETE FROM detalle_pedido
WHERE pedido_id = @p AND producto_id = @prod;
""";

using (var cmd = new MySqlCommand(d1, conn, tx))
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
       Console.WriteLine("\nRF5 — Demostrar rollback");

using var conn = new MySqlConnection(_csPractico);
conn.Open();

int id = 1;

// =========================
// PRECIO ANTES
// =========================
string sqlSelect = """
SELECT precio
FROM productos
WHERE id = @id;
""";

decimal antes;

using (var cmd = new MySqlCommand(sqlSelect, conn))
{
    cmd.Parameters.AddWithValue("@id", id);
    antes = Convert.ToDecimal(cmd.ExecuteScalar());
}

Console.WriteLine($"Precio del producto #{id} ANTES: ${antes:F2}");

using var tx = conn.BeginTransaction();

try
{
    using (var cmd = new MySqlCommand(
        "UPDATE productos SET precio = 1 WHERE id = @id",
        conn, tx))
    {
        cmd.Parameters.AddWithValue("@id", id);
        cmd.ExecuteNonQuery();
    }

    Console.WriteLine("UPDATE aplicado (precio -> 1) dentro de la transacción.");

    throw new Exception("Error simulado: algo salió mal.");

    // tx.Commit();
}
catch (Exception ex)
{
    tx.Rollback();
    Console.WriteLine($"Excepción capturada -> ROLLBACK. ({ex.Message})");
}

// =========================
// PRECIO DESPUÉS
// =========================
decimal despues;

using (var cmd = new MySqlCommand(sqlSelect, conn))
{
    cmd.Parameters.AddWithValue("@id", id);
    despues = Convert.ToDecimal(cmd.ExecuteScalar());
}

Console.WriteLine($"Precio del producto #{id} DESPUÉS: ${despues:F2}");

if (antes == despues)
{
    Console.WriteLine("OK: el rollback funcionó, el dato NO cambió");
}
else
{
    Console.WriteLine("ERROR: el rollback NO funcionó");
} 
    
    }
}