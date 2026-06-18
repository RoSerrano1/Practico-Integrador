using Npgsql;

namespace PracticoIntegrador.Datos;

public class AccesoPostgres : IAccesoDatos
{
    private readonly string _csAdmin =
        "Host=localhost;Port=5432;Database=tienda;Username=postgres;Password=postgres";

    private readonly string _csPractico =
        "Host=localhost;Port=5432;Database=practico;Username=postgres;Password=postgres";

 public void CrearEstructura()
{
    Console.WriteLine("\nRF2 - Crear estructura");

    // =========================
    // 1. CONEXIÓN A POSTGRES ADMIN
    // =========================
    using (var conn = new NpgsqlConnection(_csAdmin))
    {
        conn.Open();

        string verificar =
            "SELECT 1 FROM pg_database WHERE datname='practico'";

        using var cmdVerificar =
            new NpgsqlCommand(verificar, conn);

        var existe = cmdVerificar.ExecuteScalar();

        if (existe == null)
        {
            using var cmdCrear =
                new NpgsqlCommand("CREATE DATABASE practico", conn);

            cmdCrear.ExecuteNonQuery();

            Console.WriteLine("Base 'practico' creada.");
        }
        else
        {
            Console.WriteLine("Base 'practico' ya existe.");
        }
    }

    // =========================
    // 2. CONEXIÓN A BASE PRACTICO
    // =========================
    using var connPractico =
        new NpgsqlConnection(_csPractico);

    connPractico.Open();

    Console.WriteLine("Conectado a practico");

    // =========================
    // 3. DROP TABLES (ORDEN CORRECTO)
    // =========================
    string dropSql = """
    DROP TABLE IF EXISTS detalle_pedido;
    DROP TABLE IF EXISTS pedidos;
    DROP TABLE IF EXISTS productos;
    DROP TABLE IF EXISTS clientes;
    DROP TABLE IF EXISTS categorias;
    """;

    using (var cmdDrop = new NpgsqlCommand(dropSql, connPractico))
    {
        cmdDrop.ExecuteNonQuery();
    }

    // =========================
    // 4. CREATE TABLAS
    // =========================

    // 4.1 Categorias
    string categoriasSql = """
    CREATE TABLE categorias(
        id SERIAL PRIMARY KEY,
        nombre VARCHAR(100) NOT NULL
    );
    """;

    using (var cmd = new NpgsqlCommand(categoriasSql, connPractico))
    {
        cmd.ExecuteNonQuery();
    }

    Console.WriteLine("Tabla categorias creada");

    // 4.2 Clientes
    string clientesSql = """
    CREATE TABLE clientes(
        id SERIAL PRIMARY KEY,
        nombre VARCHAR(100) NOT NULL,
        email VARCHAR(150) NOT NULL
    );
    """;

    using (var cmd = new NpgsqlCommand(clientesSql, connPractico))
    {
        cmd.ExecuteNonQuery();
    }

    Console.WriteLine("Tabla clientes creada");

    // 4.3 Productos
    string productosSql = """
    CREATE TABLE productos(
        id SERIAL PRIMARY KEY,
        nombre VARCHAR(150) NOT NULL,
        precio DECIMAL(18,2) NOT NULL,
        categoria_id INT NOT NULL,
        FOREIGN KEY (categoria_id) REFERENCES categorias(id)
    );
    """;

    using (var cmd = new NpgsqlCommand(productosSql, connPractico))
    {
        cmd.ExecuteNonQuery();
    }

    Console.WriteLine("Tabla productos creada");

    // 4.4 Pedidos
    string pedidosSql = """
    CREATE TABLE pedidos(
        id SERIAL PRIMARY KEY,
        cliente_id INT NOT NULL,
        fecha TIMESTAMP NOT NULL,
        FOREIGN KEY (cliente_id) REFERENCES clientes(id)
    );
    """;

    using (var cmd = new NpgsqlCommand(pedidosSql, connPractico))
    {
        cmd.ExecuteNonQuery();
    }

    Console.WriteLine("Tabla pedidos creada");

    // 4.5 Detalle Pedido
    string detalleSql = """
    CREATE TABLE detalle_pedido(
        pedido_id INT NOT NULL,
        producto_id INT NOT NULL,
        cantidad INT NOT NULL,
        precio_unitario DECIMAL(18,2) NOT NULL,
        PRIMARY KEY (pedido_id, producto_id),
        FOREIGN KEY (pedido_id) REFERENCES pedidos(id),
        FOREIGN KEY (producto_id) REFERENCES productos(id)
    );
    """;

    using (var cmd = new NpgsqlCommand(detalleSql, connPractico))
    {
        cmd.ExecuteNonQuery();
    }

    Console.WriteLine("Tabla detalle_pedido creada");
}
public void InsertarDatosPrueba()
{
    Console.WriteLine("\nRF3 - Insertar datos de prueba");

    using var conn = new NpgsqlConnection(_csPractico);
    conn.Open();

    using var tx = conn.BeginTransaction();

    try
    {
        // =========================
        // 1. CATEGORIAS
        // =========================
        string sqlCat = """
        INSERT INTO categorias(nombre) VALUES
        ('Electrónica'),
        ('Libros'),
        ('Hogar')
        RETURNING id;
        """;

        var cmdCat = new NpgsqlCommand(sqlCat, conn, tx);
        var readerCat = cmdCat.ExecuteReader();

        var categorias = new List<int>();

        while (readerCat.Read())
            categorias.Add(readerCat.GetInt32(0));

        readerCat.Close();

        // =========================
        // 2. CLIENTES
        // =========================
        string sqlCli = """
        INSERT INTO clientes(nombre, email) VALUES
        ('Juan Pérez', 'juan@mail.com'),
        ('Ana Gómez', 'ana@mail.com')
        RETURNING id;
        """;

        var cmdCli = new NpgsqlCommand(sqlCli, conn, tx);
        var readerCli = cmdCli.ExecuteReader();

        var clientes = new List<int>();

        while (readerCli.Read())
            clientes.Add(readerCli.GetInt32(0));

        readerCli.Close();

        // =========================
        // 3. PRODUCTOS
        // =========================
        string sqlProd = """
        INSERT INTO productos(nombre, precio, categoria_id) VALUES
        ('Notebook 14"', 850000, @cat1),
        ('Mouse inalámbrico', 12000, @cat1),
        ('Teclado mecánico', 35000, @cat1),
        ('Clean Code', 28000, @cat2),
        ('Lámpara LED', 15000, @cat3)
        RETURNING id;
        """;

        var cmdProd = new NpgsqlCommand(sqlProd, conn, tx);
        cmdProd.Parameters.AddWithValue("@cat1", categorias[0]);
        cmdProd.Parameters.AddWithValue("@cat2", categorias[1]);
        cmdProd.Parameters.AddWithValue("@cat3", categorias[2]);

        var readerProd = cmdProd.ExecuteReader();

        var productos = new List<int>();

        while (readerProd.Read())
            productos.Add(readerProd.GetInt32(0));

        readerProd.Close();

        // =========================
        // 4. PEDIDO
        // =========================
        string sqlPed = """
        INSERT INTO pedidos(cliente_id, fecha)
        VALUES (@cli, NOW())
        RETURNING id;
        """;

        var cmdPed = new NpgsqlCommand(sqlPed, conn, tx);
        cmdPed.Parameters.AddWithValue("@cli", clientes[0]);

        int pedidoId = (int)cmdPed.ExecuteScalar();

        // =========================
        // 5. DETALLE PEDIDO
        // =========================
        string sqlDet = """
        INSERT INTO detalle_pedido
        (pedido_id, producto_id, cantidad, precio_unitario)
        VALUES
        (@p1, @prod1, 1, 850000),
        (@p1, @prod2, 2, 12000),
        (@p1, @prod3, 1, 35000);
        """;

        var cmdDet = new NpgsqlCommand(sqlDet, conn, tx);
        cmdDet.Parameters.AddWithValue("@p1", pedidoId);
        cmdDet.Parameters.AddWithValue("@prod1", productos[0]);
        cmdDet.Parameters.AddWithValue("@prod2", productos[1]);
        cmdDet.Parameters.AddWithValue("@prod3", productos[2]);

        cmdDet.ExecuteNonQuery();

        // =========================
        // COMMIT
        // =========================
        tx.Commit();

        Console.WriteLine("Datos de prueba insertados (commit).");
    }
    catch (Exception ex)
    {
        tx.Rollback();
        Console.WriteLine("Error: " + ex.Message);
    }
}

public void EjecutarOperaciones()
{
    Console.WriteLine("\nRF4 PostgreSQL");

    using var conn = new NpgsqlConnection(_csPractico);
    conn.Open();

    using var tx = conn.BeginTransaction();

    try
    {
        int categoriaId = 1;
        int pedidoId = 1;

        // =========================
        // C1 - Productos con categoría
        // =========================
        Console.WriteLine("\n[C1] Productos con su categoría:");

        string sqlC1 = """
        SELECT p.id, p.nombre, p.precio, c.nombre
        FROM productos p
        INNER JOIN categorias c ON p.categoria_id = c.id
        ORDER BY p.id;
        """;

        using (var cmd = new NpgsqlCommand(sqlC1, conn, tx))
        using (var dr = cmd.ExecuteReader())
        {
            while (dr.Read())
            {
                Console.WriteLine(
                    $"#{dr.GetInt32(0)} {dr.GetString(1)} - " +
                    $"${dr.GetDecimal(2)} [{dr.GetString(3)}]");
            }
        }

        // =========================
        // C2 - Detalle pedido + total
        // =========================
        Console.WriteLine($"\n[C2] Detalle y total del pedido #{pedidoId}:");

        string sqlC2 = """
        SELECT p.nombre, d.cantidad, d.precio_unitario,
               (d.cantidad * d.precio_unitario) AS subtotal
        FROM detalle_pedido d
        INNER JOIN productos p ON d.producto_id = p.id
        WHERE d.pedido_id = @id;
        """;

        decimal total = 0;

        using (var cmd = new NpgsqlCommand(sqlC2, conn, tx))
        {
            cmd.Parameters.AddWithValue("@id", pedidoId);

            using var dr = cmd.ExecuteReader();

            while (dr.Read())
            {
                string nombre = dr.GetString(0);
                int cantidad = dr.GetInt32(1);
                decimal precio = dr.GetDecimal(2);
                decimal subtotal = dr.GetDecimal(3);

                total += subtotal;

                Console.WriteLine(
                    $"{nombre} x{cantidad} @ ${precio} = ${subtotal}");
            }
        }

        Console.WriteLine($"TOTAL pedido #{pedidoId}: ${total}");

        // =========================
        // U1 - Subir precio 10%
        // =========================
        Console.WriteLine("\n[U1] Subiendo 10% precios categoría 1...");

        string sqlU1 = """
        UPDATE productos
        SET precio = precio * 1.10
        WHERE categoria_id = @cat;
        """;

        using (var cmd = new NpgsqlCommand(sqlU1, conn, tx))
        {
            cmd.Parameters.AddWithValue("@cat", categoriaId);
            int filas = cmd.ExecuteNonQuery();

            Console.WriteLine($"Se actualizaron {filas} productos.");
        }

        // =========================
        // D1 - Borrar línea detalle
        // =========================
        Console.WriteLine("\n[D1] Borrando línea de detalle...");

        string sqlD1 = """
        DELETE FROM detalle_pedido
        WHERE pedido_id = @p AND producto_id = @prod;
        """;

        using (var cmd = new NpgsqlCommand(sqlD1, conn, tx))
        {
            cmd.Parameters.AddWithValue("@p", pedidoId);
            cmd.Parameters.AddWithValue("@prod", 2);

            int filas = cmd.ExecuteNonQuery();

            Console.WriteLine($"Se borraron {filas} filas.");
        }

        // =========================
        // COMMIT
        // =========================
        tx.Commit();

        Console.WriteLine("\nOperaciones confirmadas (commit).");
    }
    catch (Exception ex)
    {
        tx.Rollback();
        Console.WriteLine("Error en RF4: " + ex.Message);
    }
}

public void DemostrarRollback()
{
    Console.WriteLine("\nRF5 PostgreSQL");

    using var conn = new NpgsqlConnection(_csPractico);
    conn.Open();

    int productoId = 1;

    // =========================
    // VER PRECIO ANTES
    // =========================
    string sqlSelect = """
    SELECT precio
    FROM productos
    WHERE id = @id;
    """;

    decimal precioAntes;

    using (var cmd = new NpgsqlCommand(sqlSelect, conn))
    {
        cmd.Parameters.AddWithValue("@id", productoId);
        precioAntes = (decimal)cmd.ExecuteScalar();
    }

    Console.WriteLine($"Precio ANTES: {precioAntes}");

    // =========================
    // TRANSACCIÓN
    // =========================
    using var tx = conn.BeginTransaction();

    try
    {
        // UPDATE dentro de transacción
        string sqlUpdate = """
        UPDATE productos
        SET precio = precio + 999999
        WHERE id = @id;
        """;

        using (var cmd = new NpgsqlCommand(sqlUpdate, conn, tx))
        {
            cmd.Parameters.AddWithValue("@id", productoId);
            cmd.ExecuteNonQuery();
        }

        Console.WriteLine("UPDATE aplicado dentro de la transacción");

        // =========================
        // FORZAR ERROR
        // =========================
        throw new Exception("Error simulado para rollback");

        // tx.Commit(); // nunca llega acá
    }
    catch (Exception ex)
    {
        tx.Rollback();
        Console.WriteLine($"Excepción capturada -> ROLLBACK ({ex.Message})");
    }

    // =========================
    // VER PRECIO DESPUÉS
    // =========================
    string sqlSelect2 = """
    SELECT precio
    FROM productos
    WHERE id = @id;
    """;

    decimal precioDespues;

    using (var cmd = new NpgsqlCommand(sqlSelect2, conn))
    {
        cmd.Parameters.AddWithValue("@id", productoId);
        precioDespues = (decimal)cmd.ExecuteScalar();
    }

    Console.WriteLine($"Precio DESPUÉS: {precioDespues}");

    // =========================
    // VALIDACIÓN FINAL
    // =========================
    if (precioAntes == precioDespues)
    {
        Console.WriteLine("OK: el rollback funcionó, el dato NO cambió.");
    }
    else
    {
        Console.WriteLine("ERROR: el rollback NO funcionó.");
    }
}
}