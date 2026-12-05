using System.Net;
using System.Text;
using DinoReader.Core;
using DinoReader.Resources.Strings;
using Sirous.Reading.Application.Reading;
using Sirous.Reading.Mobile.Shared.Waiting;

namespace DinoReader;

/// <summary>
/// The Link screen (Slice 438): Sonos opens the app with a link code, the grown-up picks the story language (the reading language first) and presses
/// Connect; the app tells the Worker, then opens the Sonos address the Worker returns so Sonos can finish. Nothing about the child is sent: the code and the language.
/// </summary>
public partial class SonosLinkPage : ContentPage
{
	private const string SonosEndpoint = StoreClient.BaseAddress + "/sonos";
	private const string JsonMime = "application/json";
	private static readonly TimeSpan CallTimeout = TimeSpan.FromSeconds(20);
	private static readonly HttpClient Http = new(new HttpClientHandler { UseCookies = false, AllowAutoRedirect = false }) { Timeout = Timeout.InfiniteTimeSpan };

	private readonly IReadOnlyList<string> _languages = SonosLink.LanguagesFor(LanguageChoice.Current());
	private readonly WaitController _wait;
	private readonly BookPurchases _purchases;
	private readonly GrownUpGate _gate;
	private readonly GrownUpMode _mode;
	private string _code = string.Empty;
	private bool _done;
	private Uri? _pendingCallback;
	private bool _connecting;
	private string? _sentProof;
	private string? _sentClaim;
	private string? _claim;
	private bool _claimResolved;
	private bool _proofSent;
	private bool _proofRefused;

	public SonosLinkPage(BookPurchases purchases, GrownUpGate gate, GrownUpMode mode)
	{
		_purchases = purchases;
		_gate = gate;
		_mode = mode;
		InitializeComponent();
		LanguagePicker.ItemsSource = _languages.Select(code => LanguageNames.NativeName(code)).ToList();
		LanguagePicker.SelectedIndex = 0;
		WaitOverlay overlay = DinoWait.OverPage();
		LinkRoot.Children.Add(overlay);
		_wait = new WaitController(overlay);
	}

	/// <summary>Sets the link code this screen connects (the router calls it before the page is shown).</summary>
	public void Load(string code)
	{
		if (_connecting)
		{
			return;
		}

		if (_code != code)
		{
			_claim = null;
			_claimResolved = false;
		}

		_code = code;
		_done = false;
		_pendingCallback = null;
		ErrorLabel.IsVisible = false;
	}

	private async void OnConnectClicked(object? sender, EventArgs e)
	{
		if (_done || _code.Length == 0)
		{
			return;
		}

		ErrorLabel.IsVisible = false;
		string language = _languages[Math.Max(0, LanguagePicker.SelectedIndex)];
		ConnectButton.IsEnabled = false;
		_connecting = true;
		try
		{
			if (_pendingCallback is { } pending)
			{
				await OpenSonosAsync(pending);
			}
			else
			{
				await ConnectAsync(language);
			}
		}
		catch (Exception ex)
		{
			// no-fallback: an unexpected failure in the connect flow is shown to the grown-up as the could-not-reach line instead of ending the app
			ShowError(AppResources.SonosLink_Failed, $"unexpected {ex.GetType().Name}");
		}
		finally
		{
			_connecting = false;
			ConnectButton.IsEnabled = true;
		}
	}

	private async Task ConnectAsync(string language)
	{
		(HttpStatusCode? status, string body) answer;
		try
		{
			answer = await _wait.RunAsync(WaitStage.GettingFile, AppResources.SonosLink_Connecting, canCancel: true, token => PostAsync(language, token));
		}
		catch (OperationCanceledException)
		{
			// no-fallback: Cancel on the wait; the grown-up stays on the screen and can press Connect again
			Log("cancelled");
			return;
		}

		if (answer.status == HttpStatusCode.NotFound)
		{
			ShowError(AppResources.SonosLink_Expired, "expired");
		}
		else if (_proofSent && SonosProofRenewal.StoreBusy((int?)answer.status))
		{
			// review 3, finding 1: the store could not be asked (429, 503): never link without the proof here, the grown-up tries again in a moment.
			// Slice 466 item 8: only when a proof was sent; a 503 on a link with no proof is the Worker or its database, which the could-not-reach line below says
			ShowError(AppResources.SonosLink_Busy, "store busy");
			ConnectButton.Text = AppResources.SonosLink_TryAgain;
		}
		else if (answer.status != HttpStatusCode.OK || SonosLink.CallbackOf(answer.body) is not { } callback)
		{
			ShowError(AppResources.SonosLink_Failed, "failed");
		}
		else
		{
			await HandBackAsync(callback, language);
		}
	}

	// Slice 439: the Dino subscription's proof goes with the link, so the speakers play the paid books; without a subscription the home is linked with the free books only. A store read that has not run yet (the app was opened by Sonos)
	// is run here, inside the Connecting wait. The Worker refuses a proof that is not a subscription's (400) or that the store does not confirm as active (403): the home is then linked without one rather than not at all.
	private async Task<(HttpStatusCode? Status, string Body)> PostAsync(string language, CancellationToken cancel)
	{
		string? proof = await SubscriptionProofAsync(cancel);
		string? claim = await ClaimForThisCodeAsync();
		(HttpStatusCode? status, string body) answer = await SendConfirmAsync(language, proof, claim, cancel);
		if (proof is not null && answer.status is HttpStatusCode.BadRequest or HttpStatusCode.Forbidden)
		{
			Log("subscription proof refused, linking without it");
			proof = null;
			answer = await SendConfirmAsync(language, null, claim, cancel);
			_proofRefused = answer.status == HttpStatusCode.OK; // Slice 466 item 6: the home is linked free-only, so the grown-up is told before Sonos opens
		}
		else
		{
			_proofRefused = false;
		}

		_proofSent = proof is not null;
		_sentProof = answer.status == HttpStatusCode.OK && SonosLink.ProofStoredOf(answer.body) ? proof : null; // review 3, finding 1: remembered only when the Worker kept it
		_sentClaim = answer.status == HttpStatusCode.OK && SonosLink.ClaimStoredOf(answer.body) ? claim : null; // Slice 466 review medium #1: remembered only when the Worker kept the claim
		return answer;
	}

	// Slice 466 item 1: a handle for this link, so a proof bought later is attached to the home with no relink; one per code, kept in SecureStorage until the link settles, so a retry (or a restart after a kill) never replaces it
	// (the Worker stores the claim each confirm sends, so a retry sends the same one). Storage design S4: null when the store cannot be read, so the home is linked without a claim.
	// Review high #5: that answer, null included, is settled once per code: an unreadable store is not asked again on a Connect retry, so a first confirm sent without a claim is never followed by one that creates a claim only in memory.
	private async Task<string?> ClaimForThisCodeAsync()
	{
		if (!_claimResolved)
		{
			_claim = await SonosLinkedProof.PendingClaimAsync(_code);
			_claimResolved = true;
		}

		return _claim;
	}

	private async Task<string?> SubscriptionProofAsync(CancellationToken cancel)
	{
		await _purchases.RefreshLastListedAsync(cancel); // review 1, finding 8: always a fresh store read, so a subscription that lapsed since the last read is not sent

		string? proof = _purchases.SubscriptionProof;
		Log(proof is null ? "no subscription proof, linking for the free books" : "linking with the subscription proof");
		return proof;
	}

	private async Task<(HttpStatusCode? Status, string Body)> SendConfirmAsync(string language, string? proof, string? claim, CancellationToken cancel)
	{
		using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancel);
		timeout.CancelAfter(CallTimeout);
		using var content = new StringContent(SonosLink.ConfirmBody(_code, language, proof, claim), Encoding.UTF8, JsonMime);
		try
		{
			using HttpResponseMessage response = await Http.PostAsync(SonosEndpoint, content, timeout.Token);
			return (response.StatusCode, await response.Content.ReadAsStringAsync(timeout.Token));
		}
		catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException && !cancel.IsCancellationRequested)
		{
			// no-fallback: an unreachable server or a timeout is shown to the grown-up as "could not reach", nothing is counted or sent
			return (null, ex.GetType().Name);
		}
	}

	private async Task HandBackAsync(Uri callback, string language)
	{
		await SonosLinkedProof.RememberAsync(_sentProof, _sentClaim); // C4: later renewals replace this proof at the Worker; a link made without one forgets the old one (review 1, finding 7)

		Log($"connected language={language}");
		if (_proofRefused)
		{
			Log("linked free-only, subscription not confirmed: told the grown-up");
			await DisplayAlertAsync(AppResources.SonosLink_Title, AppResources.SonosLink_FreeOnly, AppResources.Common_Ok);
		}

		await OpenSonosAsync(callback);
	}

	// Slice 504 (Kids category): leaving the app for Sonos is a link out, so a child who opened this screen must pass the grown-up gate first; the home stays linked either way.
	// A refused or cancelled gate keeps the callback (the code is used up) and leaves _done clear, so a later Connect press re-runs only the gate and the opening (review finding 1).
	private async Task OpenSonosAsync(Uri callback)
	{
		if (!_mode.IsGrownUp && !await _gate.RequestAsync(Navigation))
		{
			_pendingCallback = callback;
			ConnectButton.Text = AppResources.SonosLink_TryAgain;
			Log("sonos not opened: grown-up gate not passed");
			return;
		}

		_pendingCallback = null;
		_done = true;
		try
		{
			await Launcher.Default.OpenAsync(callback);
		}
		catch (Exception ex)
		{
			// no-fallback: Sonos could not be opened (the platform throws different types when no app handles the link); the grown-up sees the could-not-reach line and stays on the screen
			ShowError(AppResources.SonosLink_Failed, $"sonos not opened {ex.GetType().Name}");
			return;
		}

		if (Navigation.NavigationStack.Contains(this))
		{
			await Navigation.PopAsync();
		}
	}

	private void ShowError(string text, string marker)
	{
		ErrorLabel.Text = text;
		ErrorLabel.IsVisible = true;
		Log(marker);
	}

	private static void Log(string line)
	{
#if DEBUG
		Sirous.Reading.Mobile.Shared.Testing.TestHookLog.Write($"[SonosLink] {line}");
#endif
	}
}

/// <summary>
/// Where a Sonos link goes (Slice 438): the platform handlers (Android intent, iOS URL scene) call <see cref="Receive"/> with whatever URL opened the app; a link code
/// reaches the window once it exists (a cold start waits for <see cref="Attach"/>), anything else is ignored.
/// </summary>
public static class SonosLinkRouter
{
	private static Action<string>? _open;
	private static string? _pending;

	public static void Receive(string? link)
	{
		if (SonosLink.CodeOf(link) is not { } code)
		{
			return;
		}

		MainThread.BeginInvokeOnMainThread(() =>
		{
			if (_open is { } open)
			{
				open(code);
			}
			else
			{
				_pending = code;
			}
		});
	}

	/// <summary>The window is up: sends a link that arrived before it, and every later one, to <paramref name="open"/>.</summary>
	public static void Attach(Action<string> open)
	{
		_open = open;
		if (_pending is { } code)
		{
			_pending = null;
			open(code);
		}
	}

	/// <summary>The window is going away: a link that arrives now waits in <c>_pending</c> for the next window (only if <paramref name="open"/> is still the attached one, so a newer window is not detached).</summary>
	public static void Detach(Action<string> open)
	{
		if (_open == open)
		{
			_open = null;
		}
	}
}
