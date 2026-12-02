using System;

namespace Dataflow.Api.Exceptions;

internal class ConfigException : SystemException
{
    public ConfigException(string message) : base(message) { }
    public ConfigException(string message, Exception innerException) : base(message, innerException) { }

    public ConfigException()
    {
    }
}
