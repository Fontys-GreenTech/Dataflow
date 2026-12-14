using System;

namespace Dataflow.Core.Exceptions;

public sealed class AgentOutputException : Exception
{
    public AgentOutputException() : base()
    {
    }

    public AgentOutputException(string? message) : base(message)
    {
    }

    public AgentOutputException(string? message, Exception? innerException) : base(message, innerException)
    {
    }
}
