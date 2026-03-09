using System.Runtime.Serialization;

namespace Servicentre.ReceptionsPlus.App.Acomba;

[Serializable]
public class AcombaException : Exception {
    public int AcombaErrorCode { get; init; } = 0;
    public string AcombaErrorDesc { get; init; } = "";
    public AcombaException() { }
    public AcombaException(string message): base(message) {}
    public AcombaException(string message, Exception inner): base(message, inner) {}
    public AcombaException(string message, int errorCode, string errorDesc): base(message) { 
        AcombaErrorCode = errorCode; 
        AcombaErrorDesc = errorDesc;
    }

    // A constructor is needed for serialization when an
    // exception propagates from a remoting server to the client.
    protected AcombaException(SerializationInfo info, StreamingContext context) {}
}