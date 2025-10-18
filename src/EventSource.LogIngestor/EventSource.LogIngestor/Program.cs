// Target: net8.0-windows
// NuGet: Microsoft.Diagnostics.Tracing.TraceEvent

using System;
using Microsoft.Diagnostics.Tracing;
using Microsoft.Diagnostics.Tracing.Parsers;
using Microsoft.Diagnostics.Tracing.Session;
using Microsoft.Diagnostics.Tracing.Parsers.Kernel;

//Funciona OK, pero el problema es que si el ingestor no esta encendido, las trazas se pierden
//Esto se puede solucionar guardando en un archivo .etl circular, pero pierde un poco de eficiencia
//El archivo se crea con logman, con el ingestor y no se registra nada si no se inició alguno de ellos,
//pero para evitar esto, se puede hacer que el productor ya inicie creando una session de archivo circular .etl,
//de esta manera se estaria resguardando si los ingestores estan caidos. 

class Program
{
    // Nombre del provider de tu EventSource
    private const string ProviderName = "Tresvi-Metrics";

    // Nombre del ETW session (debe ser único en el sistema)
    private const string SessionName = "TresviMetrics-RT-Session";

    static void Main()
    {
        Console.WriteLine("Lector ETW (.NET 8) para 'Tresvi-Metrics'. Ctrl+C para salir.");

        // Obtiene el GUID del EventSource a partir del nombre (regla estándar de EventSource)
        var providerGuid = TraceEventProviders.GetEventSourceGuidFromName(ProviderName);
        Console.WriteLine($"Provider: {ProviderName}  GUID: {providerGuid}");

        // Asegurá liberar la sesión si el proceso termina
        Console.CancelKeyPress += (s, e) =>
        {
            Console.WriteLine("Cerrando sesión...");
            TraceEventSession.GetActiveSession(SessionName)?.Dispose();
        };

        // Crear/abrir una sesión de ETW en tiempo real
        using var session = new TraceEventSession(SessionName);

        // Opcional: no grabar en archivo .etl, solo realtime
        session.StopOnDispose = true;

        // Habilitar el provider del EventSource con nivel Informational (podés subir a Verbose si querés todo)
        // Keywords = 0 para no filtrar por keywords (EventSource los suele ignorar si no los definiste)
        session.EnableProvider(providerGuid, TraceEventLevel.Informational, matchAnyKeywords: 0);

        // Conectar un ETWTraceEventSource a la sesión en tiempo real
        using var source = new ETWTraceEventSource(SessionName, TraceEventSourceType.Session);

        // Parser dinámico para EventSource (lee el manifiesto en caliente)
        var dynamicParser = new DynamicTraceEventParser(source);

        // Recibir TODOS los eventos del provider y rutear por nombre (o por ID si preferís)
        dynamicParser.All += (TraceEvent data) =>
        {
            // Asegurar que viene de nuestro provider
            if (data.ProviderGuid != providerGuid) return;

            // EventSource usa como EventName el nombre del método decorado con [Event]
            switch (data.EventName)
            {
                case "RequestOk":
                    // Params: string reqId, int latencyMs
                    var reqId = data.PayloadByName("reqId") as string;
                    var latencyMs = Convert.ToInt32(data.PayloadByName("latencyMs"));
                    Console.WriteLine($"[RequestOk] reqId={reqId} latencyMs={latencyMs}");
                    break;

                case "Error":
                    // Params: string reqId, string detail
                    var eReqId = data.PayloadByName("reqId") as string;
                    var detail = data.PayloadByName("detail") as string;
                    Console.WriteLine($"[Error] reqId={eReqId} detail={detail}");
                    break;

                case "Gauge":
                    // Params: string name, double value
                    var name = data.PayloadByName("name") as string;
                    var value = Convert.ToDouble(data.PayloadByName("value"));
                    Console.WriteLine($"[Gauge] {name}={value}");
                    break;

                default:
                    // Si más adelante agregás eventos nuevos, los vas a ver acá
                    Console.WriteLine($"[Otros] {data.EventName}  Payloads={data.PayloadNames.Length}");
                    break;
            }
        };

        // Opcional: escuchar Kernel si necesitás tiempos (no requerido para tu caso)
        // new KernelTraceEventParser(source).ThreadStart += ...

        // Bucle de procesamiento (bloquea el hilo hasta Ctrl+C o Dispose)
        source.Process();

        Console.WriteLine("Sesión finalizada.");
    }
}
