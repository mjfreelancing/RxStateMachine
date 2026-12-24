namespace ConnectionLifecycle;

// The events that can happen to a connection. Firing one asks the current state what to do next.
internal enum ConnectionTrigger
{
    Connect,
    HandshakeFailed,
    HandshakeSucceeded,
    Heartbeat,
    Ping,
    Refresh,
    Disconnect
}
