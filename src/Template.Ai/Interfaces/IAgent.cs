namespace Template.Ai.Interfaces;

/// <summary>Runs a feature-specific, strongly typed agent request.</summary>
/// <remarks>Callers own input and result conversion; provider SDK types are not part of this contract.</remarks>
public interface IAgent<TData, TResult>
    where TData : class
    where TResult : class
{
    Task<TResult> RunAsync(TData data, CancellationToken cancellationToken);
}
