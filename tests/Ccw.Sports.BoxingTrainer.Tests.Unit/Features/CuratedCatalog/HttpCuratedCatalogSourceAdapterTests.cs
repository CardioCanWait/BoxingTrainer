using System.Net;
using Ccw.Sports.BoxingTrainer.Adapters.Driven.Features.CuratedCatalog.Infrastructure;
using Microsoft.Extensions.Logging.Abstractions;
using NUnit.Framework;

namespace Ccw.Sports.BoxingTrainer.Tests.Unit.Features.CuratedCatalog;

[TestFixture]
public sealed class HttpCuratedCatalogSourceAdapterTests
{
    private sealed class StubHandler(Func<HttpRequestMessage, CancellationToken, Task<HttpResponseMessage>> respond) : HttpMessageHandler
    {
        public List<Uri> Requests { get; } = [];

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Requests.Add(request.RequestUri!);
            return respond(request, cancellationToken);
        }
    }

    private static HttpCuratedCatalogSourceAdapter Adapter(StubHandler handler, TimeSpan? timeout = null) =>
        new(new HttpClient(handler) { BaseAddress = HttpCuratedCatalogSourceAdapter.DefaultBaseAddress, Timeout = timeout ?? TimeSpan.FromSeconds(30) },
            NullLogger<HttpCuratedCatalogSourceAdapter>.Instance);

    private static Task<HttpResponseMessage> Ok(byte[] body) =>
        Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK) { Content = new ByteArrayContent(body) });

    [Test]
    public async Task FetchCatalog_RequestsCatalogJsonAtSiteRoot()
    {
        var handler = new StubHandler((_, _) => Ok([1, 2, 3]));

        var bytes = await Adapter(handler).FetchCatalogAsync();

        Assert.That(bytes, Is.EqualTo(new byte[] { 1, 2, 3 }));
        Assert.That(handler.Requests.Single().AbsoluteUri, Is.EqualTo("https://boxingtrainer-data.pages.dev/catalog.json"));
    }

    [Test]
    public async Task FetchWorkout_RequestsPathRelativeToSite()
    {
        var handler = new StubHandler((_, _) => Ok([9]));

        await Adapter(handler).FetchWorkoutAsync("workouts/a-v1.json");

        Assert.That(handler.Requests.Single().AbsoluteUri, Is.EqualTo("https://boxingtrainer-data.pages.dev/workouts/a-v1.json"));
    }

    [Test]
    public async Task Fetch_ReturnsNullForErrorStatus()
    {
        var handler = new StubHandler((_, _) => Task.FromResult(new HttpResponseMessage(HttpStatusCode.NotFound)));

        Assert.That(await Adapter(handler).FetchCatalogAsync(), Is.Null);
    }

    [Test]
    public async Task Fetch_ReturnsNullWhenNetworkFails()
    {
        var handler = new StubHandler((_, _) => throw new HttpRequestException("no route"));

        Assert.That(await Adapter(handler).FetchCatalogAsync(), Is.Null);
    }

    [Test]
    public async Task Fetch_ReturnsNullOnTimeout()
    {
        var handler = new StubHandler(async (_, ct) =>
        {
            await Task.Delay(TimeSpan.FromSeconds(30), ct);
            return new HttpResponseMessage(HttpStatusCode.OK);
        });

        Assert.That(await Adapter(handler, TimeSpan.FromMilliseconds(50)).FetchCatalogAsync(), Is.Null);
    }

    [Test]
    public void Fetch_PropagatesCallerCancellation()
    {
        using var cts = new CancellationTokenSource();
        cts.Cancel();
        var handler = new StubHandler(async (_, ct) =>
        {
            await Task.Delay(TimeSpan.FromSeconds(30), ct);
            return new HttpResponseMessage(HttpStatusCode.OK);
        });

        Assert.CatchAsync<OperationCanceledException>(() => Adapter(handler).FetchCatalogAsync(cts.Token));
    }

    [Test]
    public async Task Fetch_ReturnsNullForBodyAboveLimit()
    {
        var handler = new StubHandler((_, _) => Ok(new byte[HttpCuratedCatalogSourceAdapter.MaxCatalogBytes + 1]));

        Assert.That(await Adapter(handler).FetchCatalogAsync(), Is.Null);
    }

    [TestCase("https://evil.example/x.json")]
    [TestCase("//evil.example/x.json")]
    public async Task FetchWorkout_RefusesPathsThatLeaveTheDataHostWithoutRequesting(string path)
    {
        var handler = new StubHandler((_, _) => Ok([1]));

        Assert.That(await Adapter(handler).FetchWorkoutAsync(path), Is.Null);
        Assert.That(handler.Requests, Is.Empty);
    }

    [TestCase(HttpStatusCode.MovedPermanently)]
    [TestCase(HttpStatusCode.Found)]
    [TestCase(HttpStatusCode.PermanentRedirect)]
    public async Task Fetch_TreatsRedirectsAsFailureAndIssuesNoSecondRequest(HttpStatusCode status)
    {
        var handler = new StubHandler((_, _) =>
        {
            var response = new HttpResponseMessage(status);
            response.Headers.Location = new Uri("https://evil.example/catalog.json");
            return Task.FromResult(response);
        });

        Assert.That(await Adapter(handler).FetchCatalogAsync(), Is.Null);
        Assert.That(handler.Requests, Has.Count.EqualTo(1));
    }

    [Test]
    public async Task FetchWorkout_RefusesPathThatChangesThePort()
    {
        var handler = new StubHandler((_, _) => Ok([1]));

        Assert.That(await Adapter(handler).FetchWorkoutAsync("//boxingtrainer-data.pages.dev:8443/x.json"), Is.Null);
        Assert.That(handler.Requests, Is.Empty);
    }

    /// <summary>A body that delivers nothing until cancelled, standing in for a connection that stalls after the headers.</summary>
    private sealed class StalledStream : Stream
    {
        public override bool CanRead => true;
        public override bool CanSeek => false;
        public override bool CanWrite => false;
        public override long Length => throw new NotSupportedException();
        public override long Position { get => throw new NotSupportedException(); set => throw new NotSupportedException(); }
        public override void Flush() { }
        public override int Read(byte[] buffer, int offset, int count) => throw new NotSupportedException();
        public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException();
        public override void SetLength(long value) => throw new NotSupportedException();
        public override void Write(byte[] buffer, int offset, int count) => throw new NotSupportedException();

        public override async ValueTask<int> ReadAsync(Memory<byte> buffer, CancellationToken cancellationToken = default)
        {
            await Task.Delay(Timeout.Infinite, cancellationToken);
            return 0;
        }
    }

    [Test]
    public async Task Fetch_ReturnsNullWhenTheBodyStallsAfterTheHeaders()
    {
        var handler = new StubHandler((_, _) => Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK) { Content = new StreamContent(new StalledStream()) }));

        var started = DateTime.UtcNow;
        var bytes = await Adapter(handler, TimeSpan.FromMilliseconds(100)).FetchCatalogAsync();

        Assert.That(bytes, Is.Null);
        Assert.That(DateTime.UtcNow - started, Is.LessThan(TimeSpan.FromSeconds(10)));
    }
}
