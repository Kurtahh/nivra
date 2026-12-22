using System.Diagnostics.CodeAnalysis;
using backend.Models;

namespace backend.Interfaces;

public interface IBackgroundTaskQueue
{
    ValueTask EnqueueAsync(Chat message);
    bool TryDequeue([NotNullWhen(true)] out Chat? message);
}
