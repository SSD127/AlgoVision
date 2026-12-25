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
    public EntityNotFoundException(string entityName, object key)
        : base($"{entityName} (ID: {key}) bulunamadı.") { }
}

public class AlgorithmExecutionException : AlgoVisionException
{
    public string AlgorithmName { get; }

    public AlgorithmExecutionException(string algorithmName, string message)
        : base($"'{algorithmName}' algoritması çalıştırılırken hata oluştu: {message}")
    {
        AlgorithmName = algorithmName;
    }

    public AlgorithmExecutionException(string algorithmName, string message, Exception innerException)
        : base($"'{algorithmName}' algoritması çalıştırılırken hata oluştu: {message}", innerException)
    {
        AlgorithmName = algorithmName;
    }
}

public class AnalysisServiceException : AlgoVisionException
{
    public AnalysisServiceException(string message) : base(message) { }
    public AnalysisServiceException(string message, Exception innerException) : base(message, innerException) { }
}

public class SecurityValidationException : AlgoVisionException
{
    public SecurityValidationException(string message) : base(message) { }
}
