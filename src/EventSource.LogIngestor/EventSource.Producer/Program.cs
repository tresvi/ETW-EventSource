using System;
using System.Diagnostics.Tracing;
using System.Threading;

namespace EventSource.Producer
{
    internal class Program
    {
        static void Main()
        {
            Console.WriteLine("Producer arrancó. Enviando eventos ETW cada ~200ms. Ctrl+C para salir.");
            var rnd = new Random();

            while (true)
            {
                var reqId = Guid.NewGuid().ToString("N").Substring(0, 8);
                var latency = rnd.Next(5, 120);
                MyEventSource.Log.RequestOk(reqId, latency);

                if (rnd.NextDouble() < 0.05)
                    MyEventSource.Log.Error(reqId, "This is a Random Error");

                // Métrica “gauge” de ejemplo
                MyEventSource.Log.Gauge("queue_depth", rnd.Next(0, 500));

                Thread.Sleep(200);
            }
        }
    }

    /*
     logman query providers | findstr Tresvi-Metrics
      
      rem Por nombre (si lo resuelve) o por GUID
        logman start MyEtwSession -p "Tresvi-Metrics" 0xFFFFFFFF 0x5 -ets
    rem 0xFFFFFFFF = todas las keywords, 0x5 = Informational+Warning+Error (Level=5)

    logman stop MyEtwSession -ets

    (Windows guarda el .etl en %SystemRoot%\System32\LogFiles\WMI\ con el nombre de la sesión.)
      
     
    */
}
