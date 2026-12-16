namespace RecipeApp.Web.Services;

/// <summary>
/// Waits for the user to stop typing before searching: each new call cancels the one still waiting.
/// </summary>
public sealed class Debouncer : IDisposable
{
	private CancellationTokenSource? pending;

	/// <summary>
	/// Runs the action after the delay, unless another call comes first. The action gets a token
	/// cancelled by the next call, to drop a request that is no longer needed.
	/// </summary>
	public async Task RunAsync(int delayMilliseconds, Func<CancellationToken, Task> action)
	{
		Cancel();
		pending = new CancellationTokenSource();
		var token = pending.Token;
		try
		{
			await Task.Delay(delayMilliseconds, token);
			await action(token);
		}
		catch (OperationCanceledException)
		{
		}
	}

	/// <summary>
	/// Drops the call still waiting, if any.
	/// </summary>
	public void Cancel()
	{
		pending?.Cancel();
	}

	public void Dispose()
	{
		Cancel();
	}
}
