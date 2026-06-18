using PracticoIntegrador.Datos;

Console.WriteLine("1 - PostgreSQL");
Console.WriteLine("2 - SQL Server");
Console.WriteLine("3 - MySQL");

Console.Write("Motor: ");

int opcion = int.Parse(Console.ReadLine()!);

Motor motor = (Motor)opcion;

IAccesoDatos acceso = FabricaDeMotor.Crear(motor);
Console.WriteLine($"===== MOTOR: ({motor}) =====");
acceso.CrearEstructura();

acceso.InsertarDatosPrueba();

acceso.EjecutarOperaciones();

acceso.DemostrarRollback();

Console.WriteLine($"\n===== FIN ({motor}) =====");