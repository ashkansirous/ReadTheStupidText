using DinoReader.Core;

namespace DinoReader;

/// <summary>
/// This launch's usage context (Slice 351): the install-age and launch-count buckets, worked out once at start from the first-launch day and launch count kept on the device
/// (never sent, no id), and the seconds since the launch started. One per process, like <see cref="UsageSession"/>. The two stored values go through <see cref="ILaunchStore"/>, so a test uses memory.
/// </summary>
public sealed class UsageLaunch
{
	private readonly Func<long> _tickMilliseconds;
	private readonly long _startedAt;
	private readonly ILaunchStore _store;

	/// <summary>Counts this launch: reads the stored first day and count, saves the new ones and keeps the buckets.</summary>
	public UsageLaunch(ILaunchStore store, DateOnly today, Func<long> tickMilliseconds)
	{
		_store = store;
		_tickMilliseconds = tickMilliseconds;
		_startedAt = tickMilliseconds();
		InstallAge = UsageSource.None;
		LaunchNo = UsageSource.None;
		try
		{
			LaunchHistory.Launch launch = LaunchHistory.Begin(store.FirstDay, store.Launches, today);
			InstallAge = launch.InstallAge;
			LaunchNo = launch.LaunchNo;
			store.Save(launch.FirstDay, launch.Number);
			ListenNo = UsageContext.ListenNoOf(store.Listens); // Slice 500
		}
		catch (Exception)
		{
			// no-fallback: the failure is kept in StoreFailed and UsageCounter reports it once it is built (a preference that cannot be read leaves the buckets "none", never stops the counter)
			StoreFailed = true;
		}
	}

	/// <summary>True when the stored launch history could not be read or saved (Slice 351): the buckets are then "none" or unsaved, and the counter reports it.</summary>
	public bool StoreFailed { get; private set; }

	/// <summary>
	/// Slice 500: the range (<see cref="UsageContext.ListenNoOf"/>) of how many listens this phone has had so far; the count itself stays in <see cref="ILaunchStore"/> and is never sent.
	/// "none" when the stored count could not be read or saved.
	/// </summary>
	public string ListenNo { get; private set; } = UsageSource.None;

	/// <summary>Slice 500: counts one more listen (a book_listened) on this phone, saves it and updates <see cref="ListenNo"/>; the count is capped, so it never overflows.</summary>
	public void CountListen()
	{
		try
		{
			int listens = Math.Min(Math.Max(_store.Listens, 0), MaxListens - 1) + 1;
			_store.SaveListens(listens);
			ListenNo = UsageContext.ListenNoOf(listens);
		}
		catch (Exception)
		{
			// no-fallback: the failure is kept in StoreFailed and UsageCounter reports it once (a preference that cannot be saved leaves the range "none", never stops the counter)
			StoreFailed = true;
			ListenNo = UsageSource.None;
		}
	}

	private const int MaxListens = 1_000_000;

	/// <summary>A <see cref="UsageContext"/> install-age bucket.</summary>
	public string InstallAge { get; private set; }

	/// <summary>A <see cref="UsageContext"/> launch-count bucket.</summary>
	public string LaunchNo { get; private set; }

	/// <summary>Whole seconds since this launch started, capped at a day.</summary>
	public int SinceLaunch() => UsageContext.SinceLaunchOf(TimeSpan.FromMilliseconds(_tickMilliseconds() - _startedAt));
}

/// <summary>Where the first-launch day and the launch count live between launches (preferences on a device).</summary>
public interface ILaunchStore
{
	/// <summary>The day of the first launch (yyyy-MM-dd), or null before any launch.</summary>
	string? FirstDay { get; }

	/// <summary>How many launches were counted so far (0 before any).</summary>
	int Launches { get; }

	void Save(string firstDay, int launches);

	/// <summary>Slice 500: how many listens (book_listened) this phone has had so far (0 before any); kept on the device, never sent as a number.</summary>
	int Listens { get; }

	void SaveListens(int listens);
}
