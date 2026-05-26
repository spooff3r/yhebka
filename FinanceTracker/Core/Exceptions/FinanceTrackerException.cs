// Файл: FinanceTracker/Core/Exceptions/FinanceTrackerException.cs
namespace FinanceTracker.Core.Exceptions;

/// <summary>
/// Базовое исключение приложения FinanceTracker.
/// </summary>
public class FinanceTrackerException : Exception
{
    /// <summary>
    /// Создаёт исключение приложения.
    /// </summary>
    /// <param name="message">Текст ошибки.</param>
    public FinanceTrackerException(string message)
        : base(message)
    {
    }

    /// <summary>
    /// Создаёт исключение приложения с внутренней причиной.
    /// </summary>
    /// <param name="message">Текст ошибки.</param>
    /// <param name="innerException">Исходное исключение.</param>
    public FinanceTrackerException(string message, Exception innerException)
        : base(message, innerException)
    {
    }
}

/// <summary>
/// Исключение для ситуации, когда транзакция не найдена.
/// </summary>
public sealed class TransactionNotFoundException : FinanceTrackerException
{
    /// <summary>
    /// Создаёт исключение отсутствующей транзакции.
    /// </summary>
    /// <param name="id">Идентификатор операции.</param>
    public TransactionNotFoundException(Guid id)
        : base($"Транзакция с идентификатором '{id}' не найдена.")
    {
    }
}
