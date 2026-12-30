// A device goes online and offline as connection events arrive. The events are an observable, and the machine
// is connected to it, so the program never calls Fire. One of the events makes no sense when it arrives; it is
// reported, and the events after it are still processed.
using System.Reactive.Linq;
using DeviceConnection;
using RxStateMachine;

// The device starts Offline. Each state accepts only the event that makes sense in it.
using var device = new StateMachine<DeviceState, DeviceEvent>(DeviceState.Offline);

device.Configure(DeviceState.Offline).Permit(DeviceEvent.Connected, DeviceState.Online);
device.Configure(DeviceState.Online).Permit(DeviceEvent.Dropped, DeviceState.Offline);

// The connection events. In an application they would come from a network library or a message queue; an array
// turned into an observable gives the same events every time, with no waiting. The second Dropped is the odd
// one: the device is already Offline, which does not accept it.
var events = new[]
{
    DeviceEvent.Connected,
    DeviceEvent.Dropped,
    DeviceEvent.Dropped,
    DeviceEvent.Connected
}.ToObservable();

using var status = device.States.Subscribe(state => Console.WriteLine($"The device is {state}."));

// An event from an observable has no caller to throw an exception to, so a failure is reported on Errors, with
// the event, the state it failed in and the exception. Subscribe before connecting: while nobody is subscribed
// to Errors, the exception is thrown back into the source instead, which usually ends it.
using var failures = device.Errors.Subscribe(error =>
    Console.WriteLine($"{error.Trigger} could not be processed while {error.State}."));

// A second subscriber, only so that the program can check itself at the end.
var failed = new List<DeviceEvent>();
using var checking = device.Errors.Subscribe(error => failed.Add(error.Trigger));

// Connect the observable. Every event it emits is fired as a trigger, in order. This source emits everything
// at once, so all four events have been processed when FireFrom returns; a live source would carry on in the
// background. Disposing the result disconnects the source and leaves the device as it is.
using var input = device.FireFrom(events);

// The exit code tells the build whether the sample worked: 0 when only the odd event failed and the last
// event was still processed.
return failed.SequenceEqual([DeviceEvent.Dropped]) && device.State == DeviceState.Online ? 0 : 1;
