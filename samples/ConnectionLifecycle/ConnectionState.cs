namespace ConnectionLifecycle;

// The states a connection can be in. The machine is always in exactly one of them.
internal enum ConnectionState
{
    Disconnected,
    Connecting,
    Connected
}
