using Taxi.Shared.Realtime;

namespace Taxi.Modules.Messaging.Application.Realtime;

/// <summary>A connection that is open on this server.</summary>
/// <param name="Id">Its name within the hub.</param>
/// <param name="Hub">The hub.</param>
/// <param name="SessionId">The session that opened it.</param>
/// <param name="Groups">What it receives. For staff these are the permissions of the moment it opened.</param>
/// <param name="Close">Closes it.</param>
internal sealed record OpenConnection(
    string Id, RealtimeHubs Hub, Guid SessionId, IReadOnlySet<string> Groups, Action Close);

/// <summary>
/// The connections of this server, so that it can close them. Each server closes its own ones, and none
/// needs this list to send something.
/// </summary>
internal sealed class OpenConnections
{
    private readonly Lock _lock = new();
    private readonly IChannelCarrier _carrier;

    // The connections of a session in the order in which they were opened.
    private readonly Dictionary<Guid, List<OpenConnection>> _sessions = [];

    public OpenConnections(IChannelCarrier carrier)
    {
        _carrier = carrier;
        carrier.Lost += CloseAll;
    }

    /// <summary>What <see cref="IsHeard"/> compares. Nothing while no connection may open.</summary>
    public int? Turn => _carrier.Turn;

    /// <summary>Whether everything that was sent since that turn reached the groups of this server.</summary>
    public bool IsHeard(int turn) => _carrier.Turn == turn;

    /// <summary>Notes a new connection. When its session has too many, the oldest one closes.</summary>
    public void Add(OpenConnection connection)
    {
        var limit = connection.Hub == RealtimeHubs.Admin ? RealtimeTimes.ConnectionsOfPanel : RealtimeTimes.ConnectionsOfApp;
        OpenConnection? oldest = null;
        lock (_lock)
        {
            if (!_sessions.TryGetValue(connection.SessionId, out var others))
            {
                _sessions[connection.SessionId] = others = [];
            }

            others.Add(connection);
            if (others.Count > limit)
            {
                oldest = others[0];
                others.RemoveAt(0);
            }
        }

        oldest?.Close();
    }

    /// <summary>Forgets a connection that has closed.</summary>
    public void Remove(Guid sessionId, string id)
    {
        lock (_lock)
        {
            if (_sessions.TryGetValue(sessionId, out var others)
                && others.RemoveAll(connection => connection.Id == id) > 0
                && others.Count == 0)
            {
                _sessions.Remove(sessionId);
            }
        }
    }

    /// <summary>Closes every connection of a session.</summary>
    public void CloseSession(Guid sessionId)
    {
        List<OpenConnection>? closing;
        lock (_lock)
        {
            _sessions.Remove(sessionId, out closing);
        }

        closing?.ForEach(connection => connection.Close());
    }

    /// <summary>Closes every connection, because no message reaches it any more. Its app reads through REST until it has another one (N-08).</summary>
    private void CloseAll()
    {
        List<OpenConnection> closing;
        lock (_lock)
        {
            closing = [.. _sessions.Values.SelectMany(connections => connections)];
            _sessions.Clear();
        }

        closing.ForEach(connection => connection.Close());
    }

    /// <summary>What is open at this moment on some of the hubs, by its session.</summary>
    public IReadOnlyDictionary<Guid, IReadOnlyList<OpenConnection>> Of(RealtimeHubs hubs)
    {
        lock (_lock)
        {
            return _sessions
                .Where(session => hubs.HasFlag(session.Value[0].Hub))
                .ToDictionary(session => session.Key, session => (IReadOnlyList<OpenConnection>)[.. session.Value]);
        }
    }
}
