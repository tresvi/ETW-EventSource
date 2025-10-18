using System;
using System.Collections.Generic;
using System.Diagnostics.Tracing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace EventSource.Producer
{
    [EventSource(Name = "Tresvi-Metrics")]
    internal class MyEventSource: System.Diagnostics.Tracing.EventSource
    {
        public static readonly MyEventSource Log = new MyEventSource();

        // IDs únicos por evento
        [Event(1, Level = EventLevel.Informational, Message = "Request {0} ok en {1} ms")]
        public void RequestOk(string reqId, int latencyMs) 
        {
            WriteEvent(1, reqId, latencyMs);
        }

        [Event(2, Level = EventLevel.Error, Message = "Error {0} ({1})")]
        public void Error(string reqId, string detail) 
        {
            WriteEvent(2, reqId, detail);
        }

        [Event(3, Level = EventLevel.Informational, Message = "Gauge {0}={1}")]
        public void Gauge(string name, double value) 
        {
            WriteEvent(3, name, value);
        } 
    }
}
