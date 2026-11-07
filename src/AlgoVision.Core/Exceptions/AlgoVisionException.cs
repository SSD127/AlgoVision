namespace AlgoVision.Core.Exceptions;

public class AlgoVisionException : Exception
{
    public AlgoVisionException(string message) : base(message) { }
    public AlgoVisionException(string message, Exception innerException) : base(message, innerException) { }
}

public class ValidationException : AlgoVisionException
{
    public ValidationException(string message) : base(message) { }
}

public class EntityNotFoundException : AlgoVisionException
{
    public string EntityName { get; }
    public object Key { get; }

    public EntityNotFoundException(string entityName, object key)
        : base($"{entityName} with key '{key}' was not found.")
    {
        EntityName = entityName;
        Key = key;
    }
}

public class AlgorithmExecutionException : AlgoVisionException
{
    public string AlgorithmName { get; }

    public AlgorithmExecutionException(string algorithmName, string message, Exception? innerException = null)
        : base($"Error executing algorithm '{algorithmName}': {message}", innerException ?? new Exception(message))
    {
        AlgorithmName = algorithmName;
    }
}
