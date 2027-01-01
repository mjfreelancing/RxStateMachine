using System.Collections.ObjectModel;
using System.Diagnostics;
using System.Runtime.CompilerServices;
using RxStateMachine.Collections;
using RxStateMachine.Configuration;
using RxStateMachine.Definitions;
using RxStateMachine.Streams;
using RxStateMachine.Transitions;
using RxStateMachine.Triggers;

namespace RxStateMachine;

/// <summary>
/// A state machine: it holds a current state, and moves between states when triggers are fired, as each
/// state's configuration permits.
/// </summary>
/// <remarks>
/// <para>
/// Each state is configured through <see cref="Configure(TState)" />. Configuration closes at the first call to
/// <see cref="Fire(TTrigger)" /> or <see cref="Fire{TPayload}(TriggerWithPayload{TTrigger, TPayload}, TPayload)" />, or to either
/// <see cref="FireAsync(TTrigger, CancellationToken)" /> method, that passes its argument checks, after which any configuration
/// call throws <see cref="InvalidOperationException" />.
/// A call rejected for its arguments leaves configuration open.
/// </para>
/// <para>
/// States and triggers are compared with <see cref="EqualityComparer{T}.Default" />, so a state or trigger type
/// needs stable equality: an enum, a string, a number or a record are suitable; a class without its own
/// equality is compared by reference. Mutating a state object the machine holds is unsafe, because the
/// machine may no longer find its configuration.
/// </para>
/// <para>
/// A machine is not thread-safe: the caller serialises access. A call to fire a trigger, or to evaluate one with
/// <see cref="EvaluateTriggers" />, from another thread while a firing or an evaluation is in progress throws
/// <see cref="InvalidOperationException" />; calls from different threads that do not overlap are allowed. A firing that
/// <see cref="FireAsync(TTrigger, CancellationToken)" /> started is in progress until its task completes, and until then such
/// a call from outside it throws on any thread. The same holds for a query that <see cref="EvaluateTriggersAsync" /> or
/// <see cref="EvaluateTriggerAsync(TTrigger, CancellationToken)" /> started. Finish
/// configuring the machine before other threads use it: a configuration call that overlaps another call is not always
/// detected.
/// </para>
/// <para>
/// The machine can be observed through <see cref="States" />, <see cref="Transitioned" />,
/// <see cref="TransitionCompleted" />, <see cref="Blocked" /> and <see cref="Errors" />. Subscribers are notified
/// synchronously, on the thread that is firing and before the call that fired the trigger returns, so a slow subscriber
/// delays the firing. Subscribing to these streams, and unsubscribing from any stream, are safe from any thread, including
/// while another thread is firing.
/// </para>
/// <para>
/// <see cref="TriggerEvaluations" /> reports what the machine would do with each trigger, whenever a trigger it ran
/// changes that. Its values come from running guards, so subscribing to it is not safe while another thread uses the
/// machine.
/// </para>
/// <para>
/// A subscriber behaves as an action does. A trigger it fires is queued. An exception it throws leaves the call
/// that fired the trigger unchanged, and skips the rest of the firing: the subscribers after it, the streams not
/// yet notified and the remaining actions. The machine stays in the state it is in at that moment, which after a
/// transition is the destination, and the subscriber stays subscribed.
/// </para>
/// <para>
/// Disposing the machine ends its inputs and completes its streams, which complete at no other time. A machine that
/// is neither observed nor connected to a source holds nothing that needs disposing.
/// </para>
/// </remarks>
/// <typeparam name="TState">The type of the machine's states.</typeparam>
/// <typeparam name="TTrigger">The type of the machine's triggers.</typeparam>
public sealed partial class StateMachine<TState, TTrigger> : IDisposable
    where TState : notnull
    where TTrigger : notnull
{
    // Takes the place of the active thread's id while the machine is disposed between firings. A thread's id is positive.
    private const int DisposingThreadId = -1;

    // Takes the place of the active thread's id during an async firing, which can change thread whenever it waits.
    private const int AsyncFiringId = -2;

    // Does the same during an async query made from outside a firing.
    private const int AsyncQueryId = -3;

    private readonly Dictionary<TState, StateConfiguration<TState, TTrigger>> _configurations = [];
    private readonly Dictionary<TTrigger, Type> _payloadTypes = [];

    // What the configuration names, in the order it first names each, which the dictionaries do not promise.
    private readonly OrderedSet<TState> _namedStates = new();
    private readonly OrderedSet<TTrigger> _namedTriggers = new();
    private readonly TState _initialState;
    private readonly Queue<(TTrigger Trigger, object? Payload, bool IsInput, CancellationToken CancellationToken)> _queuedTriggers = [];
    private readonly StateStream<TState> _states;
    private readonly NotificationStream<Transition<TState, TTrigger>> _transitioned = new();
    private readonly NotificationStream<Transition<TState, TTrigger>> _transitionCompleted = new();
    private readonly NotificationStream<Transition<TState, TTrigger>> _blocked = new();
    private readonly ErrorStream<StateMachineError<TState, TTrigger>> _errors = new();
    private readonly TriggerEvaluationStream<TTrigger> _triggerEvaluations;
    private readonly TriggerInputList _inputs = new();
    private bool _isConfigurationClosed;
    private bool _hasAsyncGuards;

    // The thread that is firing a trigger or running a query, or 0. Guards run only on the thread that holds the machine.
    // An async firing or query has an id of its own instead, because it can change thread.
    private int _activeThreadId;

    // Volatile, because work that an async firing started can read it on another thread.
    private volatile bool _isDeciding;

    // Disposal is requested at any time, but takes effect only between triggers, so the two are recorded separately.
    private volatile bool _isDisposeRequested;
    private volatile bool _isDisposed;

    /// <summary>
    /// Gets the current state.
    /// </summary>
    /// <exception cref="ObjectDisposedException">The machine is disposed.</exception>
    public TState State
    {
        get
        {
            ThrowIfDisposed();

            return field;
        }
        private set;
    }

    /// <summary>
    /// Gets the stream of the machine's state: the current state, then each change. It is not the list of
    /// configured states.
    /// </summary>
    /// <remarks>
    /// <para>
    /// The stream is hot, and replays one value: a new subscriber receives the current state while it subscribes,
    /// on the subscribing thread, and then every later change. A change is notified on the thread that is firing,
    /// after <see cref="Transitioned" /> and before the destination's entry actions. A reentry is not notified,
    /// because the state did not change. The stream never calls <see cref="IObserver{T}.OnError" />, and completes when
    /// the machine is disposed; subscribing after that throws <see cref="ObjectDisposedException" />.
    /// </para>
    /// <para>
    /// When a subscriber to <see cref="Transitioned" /> throws, that change is not notified here; <see cref="State" />
    /// and a new subscriber still give the new state. When a new subscriber throws while it receives the current
    /// state, the exception leaves the call that subscribed it, and it is not subscribed.
    /// </para>
    /// </remarks>
    public IObservable<TState> States => _states;

    /// <summary>
    /// Gets the stream of transitions, each notified when the machine's state becomes the destination.
    /// </summary>
    /// <remarks>
    /// <para>
    /// The stream is hot and replays nothing: a subscriber receives only the transitions after it subscribes. Each
    /// is notified on the thread that is firing, after the transition action and before the destination's entry
    /// actions, so <see cref="State" /> is already the destination. The stream never calls
    /// <see cref="IObserver{T}.OnError" />, and completes when the machine is disposed; subscribing after that throws
    /// <see cref="ObjectDisposedException" />.
    /// </para>
    /// <para>
    /// The stream carries results of kind <see cref="TransitionKind.Transitioned" /> and
    /// <see cref="TransitionKind.Reentered" />; the kind <see cref="TransitionKind.Transitioned" /> alone excludes
    /// reentries, which <see cref="Transition{TState, TTrigger}.IsReentry" /> identifies. A blocked, internal or
    /// queued result never appears here; a blocked one is notified on <see cref="Blocked" />.
    /// </para>
    /// </remarks>
    public IObservable<Transition<TState, TTrigger>> Transitioned => _transitioned;

    /// <summary>
    /// Gets the stream of finished transitions, each notified after the destination's last entry action.
    /// </summary>
    /// <remarks>
    /// The stream is hot and replays nothing. It carries the same transitions as <see cref="Transitioned" />, on
    /// the thread that is firing, except one whose entry action threw, because that transition did not finish. The
    /// stream never calls <see cref="IObserver{T}.OnError" />, and completes when the machine is disposed; subscribing
    /// after that throws <see cref="ObjectDisposedException" />.
    /// </remarks>
    public IObservable<Transition<TState, TTrigger>> TransitionCompleted => _transitionCompleted;

    /// <summary>
    /// Gets the stream of blocked triggers, each with the guards that failed, whether it was fired by a call to
    /// <see cref="Fire(TTrigger)" />, came from a connected source or was queued.
    /// </summary>
    /// <remarks>
    /// The stream is hot and replays nothing. Each result is of kind <see cref="TransitionKind.Blocked" />, and is notified
    /// on the thread that is firing, after the guards have failed and before the call that fired the trigger returns it.
    /// An exception thrown by a subscriber leaves the firing, with the state unchanged. A guard that failed before another
    /// passed, or before the fallback applied, is not reported. The stream never calls
    /// <see cref="IObserver{T}.OnError" />, and completes when the machine is disposed; subscribing after that throws
    /// <see cref="ObjectDisposedException" />.
    /// </remarks>
    public IObservable<Transition<TState, TTrigger>> Blocked => _blocked;

    /// <summary>
    /// Gets the stream of what the machine would do with each trigger: the list <see cref="EvaluateTriggers" /> returns
    /// now, then each list that differs from the last one the subscriber received.
    /// </summary>
    /// <remarks>
    /// <para>
    /// The stream is hot. A new subscriber receives a freshly evaluated list while it subscribes. After that the guards
    /// run once for each trigger that moved the machine, re-entered a state or ran an internal transition, after
    /// <see cref="TransitionCompleted" /> and on the thread that is firing. No guard runs while nobody is subscribed. The
    /// stream never calls <see cref="IObserver{T}.OnError" />, and completes when the machine is disposed; subscribing
    /// after that throws <see cref="ObjectDisposedException" />.
    /// </para>
    /// <para>
    /// The list can be out of date: a change to the data a guard reads is not noticed until a trigger is processed, nor is
    /// a configuration change, and a firing that fails is not notified. <see cref="EvaluateTriggers" /> is always current.
    /// </para>
    /// <para>
    /// An exception thrown by a guard for a notification leaves the firing, as a subscriber's does; the transition has
    /// already finished. When a guard or the observer throws for the first list, the exception leaves the call that
    /// subscribed, and the observer is not subscribed. The same happens when a trigger the observer fires from its first
    /// list fails: that trigger runs after the list is received and before the call returns.
    /// </para>
    /// <para>
    /// Subscribing throws <see cref="InvalidOperationException" /> where <see cref="EvaluateTriggers" /> does: from a guard or
    /// a destination function, and while another thread is firing or evaluating a trigger. It also throws when any guard of the
    /// machine is async, in whichever state, because the stream runs guards without waiting for them. Configuring an async guard
    /// throws while the stream has a subscriber. Call <see cref="EvaluateTriggersAsync" /> after each firing instead.
    /// </para>
    /// </remarks>
    public IObservable<IReadOnlyList<TriggerEvaluation<TTrigger>>> TriggerEvaluations => _triggerEvaluations;

    /// <summary>
    /// Gets the stream of failures of triggers that came from a connected source, and so have no caller to throw to.
    /// </summary>
    /// <remarks>
    /// <para>
    /// The stream is hot and replays nothing. While it has a subscriber, a trigger from a source connected with
    /// <see cref="FireFrom(IObservable{TTrigger})" /> that fails is notified here, and the source stays connected and
    /// can emit the next one. While it has none, the exception is thrown back into the source instead, so that a
    /// failure nobody watches is not lost.
    /// </para>
    /// <para>
    /// A trigger fails when the state does not handle it, when a guard, an action, a destination function or a
    /// subscriber throws, when another thread is firing or evaluating triggers, or when a call to <see cref="Fire(TTrigger)" /> would reject
    /// its arguments. When an action or a subscriber fires a trigger that fails, it is reported here too if a source's
    /// trigger started it all. A blocked trigger is not a failure. A failure of a call to
    /// <see cref="Fire(TTrigger)" /> is thrown to its caller and never appears here.
    /// </para>
    /// <para>
    /// The notification arrives on the thread the trigger failed on, after the triggers queued behind it are
    /// discarded. A subscriber can fire a trigger to recover: it is queued, and runs next, unless the failure was
    /// that another thread holds the machine. Failures on several threads are notified one at a time. An exception thrown by
    /// a subscriber is thrown into the source and is not reported again. The stream never calls
    /// <see cref="IObserver{T}.OnError" />, and completes when the machine is disposed; subscribing after that throws
    /// <see cref="ObjectDisposedException" />.
    /// </para>
    /// </remarks>
    public IObservable<StateMachineError<TState, TTrigger>> Errors => _errors;

    /// <summary>
    /// Creates a machine in its initial state. Creating it runs no action.
    /// </summary>
    /// <param name="initialState">The state the machine starts in.</param>
    /// <exception cref="ArgumentNullException"><paramref name="initialState" /> is <see langword="null" />.</exception>
    public StateMachine(TState initialState)
    {
        ArgumentNullException.ThrowIfNull(initialState);

        State = initialState;
        _initialState = initialState;
        _namedStates.Add(initialState);
        _states = new StateStream<TState>(initialState);
        _triggerEvaluations = new TriggerEvaluationStream<TTrigger>(SubscribeToTriggerEvaluations);
    }

    /// <summary>
    /// Gets the configuration of a state, creating it the first time the state is configured. Configuring a
    /// state again adds to its existing configuration.
    /// </summary>
    /// <param name="state">The state to configure.</param>
    /// <returns>The state's configuration.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="state" /> is <see langword="null" />.</exception>
    /// <exception cref="InvalidOperationException">
    /// The configuration is closed because a trigger has been fired, or triggers are being evaluated.
    /// </exception>
    /// <exception cref="ObjectDisposedException">The machine is disposed.</exception>
    public StateConfiguration<TState, TTrigger> Configure(TState state)
    {
        ArgumentNullException.ThrowIfNull(state);

        ThrowIfDisposed();
        ThrowIfCannotConfigure(state);

        if (!_configurations.TryGetValue(state, out var configuration))
        {
            configuration = new StateConfiguration<TState, TTrigger>(this, state);
            _configurations.Add(state, configuration);
            _namedStates.Add(state);
        }

        return configuration;
    }

    /// <summary>
    /// Declares the type of a trigger's payload, and returns the descriptor used to fire the trigger with a
    /// payload and to register guards, actions and destination functions that receive it. Declaring the same
    /// type again returns an equal descriptor.
    /// </summary>
    /// <remarks>
    /// Once declared, the trigger must be fired with a payload, through
    /// <see cref="Fire{TPayload}(TriggerWithPayload{TTrigger, TPayload}, TPayload)" />. Registrations that do not use
    /// the payload may still name the trigger by its plain value.
    /// </remarks>
    /// <typeparam name="TPayload">The type of the trigger's payload. A payload is never <see langword="null" />.</typeparam>
    /// <param name="trigger">The trigger that carries the payload.</param>
    /// <returns>The descriptor for the trigger.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="trigger" /> is <see langword="null" />.</exception>
    /// <exception cref="InvalidOperationException">
    /// The trigger already has a different payload type, the configuration is closed because a trigger has
    /// been fired, or triggers are being evaluated.
    /// </exception>
    /// <exception cref="ObjectDisposedException">The machine is disposed.</exception>
    public TriggerWithPayload<TTrigger, TPayload> SetTriggerPayload<TPayload>(TTrigger trigger)
        where TPayload : notnull
    {
        ArgumentNullException.ThrowIfNull(trigger);

        ThrowIfDisposed();

        if (_isConfigurationClosed)
        {
            throw new InvalidOperationException(
                $"Trigger '{trigger}' cannot have its payload type declared: configuration closed when the first trigger was fired. " +
                "Declare payload types before firing.");
        }

        if (IsQueryRunning())
        {
            throw new InvalidOperationException(
                $"Trigger '{trigger}' cannot have its payload type declared while a query is evaluating triggers. " +
                "Declare it before the query or after it.");
        }

        if (_payloadTypes.TryGetValue(trigger, out var declaredType) && declaredType != typeof(TPayload))
        {
            throw new InvalidOperationException(
                $"Trigger '{trigger}' already has payload type '{declaredType.Name}', " +
                $"so it cannot have payload type '{typeof(TPayload).Name}' as well. " +
                "Declare each trigger's payload type once.");
        }

        _payloadTypes[trigger] = typeof(TPayload);
        _namedTriggers.Add(trigger);

        return new TriggerWithPayload<TTrigger, TPayload>(trigger);
    }
    /// <summary>
    /// Fires a trigger in the current state, and returns what happened. The first call that passes the argument
    /// checks closes the configuration.
    /// </summary>
    /// <remarks>
    /// <para>
    /// The state's guards for the trigger are evaluated first, one at a time in registration order, before
    /// any action runs. When none passes and there is no fallback, the trigger is blocked: the result's kind
    /// is <see cref="TransitionKind.Blocked" />, it lists the guards that did not pass, no action runs and the
    /// state is unchanged. A blocked trigger is returned, not thrown.
    /// </para>
    /// <para>
    /// When the trigger is permitted, the machine runs, in order: the source's exit actions; the transition
    /// action; the commit, when <see cref="State" /> becomes the destination and <see cref="Transitioned" /> and
    /// then, if the state changed, <see cref="States" /> are notified; the destination's entry actions; its entry actions for this trigger;
    /// and the notification of <see cref="TransitionCompleted" />. Every action receives the same transition this method returns.
    /// When the destination is the source, the machine re-enters it: the same actions run, and the result's
    /// kind is <see cref="TransitionKind.Reentered" />. A destination chosen by a function is selected once,
    /// after the guards and before any action, so every action receives it.
    /// </para>
    /// <para>
    /// An internal transition runs only its own action, if it has one, and leaves the state unchanged; the
    /// result's kind is <see cref="TransitionKind.Internal" />.
    /// </para>
    /// <para>
    /// An exception thrown by a guard, a destination function or an action propagates unchanged, and the rest
    /// of the firing is skipped. Nothing that already ran is undone. When a guard, a destination function, an
    /// exit action or the transition action throws, the state is unchanged; when an entry action throws, the
    /// machine stays in the destination. An exception thrown by a subscriber to a stream does the same, because
    /// subscribers are notified after the commit; one thrown by a subscriber to <see cref="Blocked" /> leaves the state
    /// unchanged. A destination function that returns <see langword="null" />,
    /// or a state missing from the possible destinations it was registered with, is treated as a fault: it throws
    /// before any action, and the state is unchanged.
    /// </para>
    /// <para>
    /// Every firing runs to completion before the next starts. A trigger fired from inside an action or a
    /// subscriber is not run at once: it is queued, and that call returns a result of kind
    /// <see cref="TransitionKind.Queued" />, whose destination is the current state. Its arguments are
    /// checked when it is fired. Queued triggers run in the order they were fired, in a loop, after the current
    /// firing's last entry action and before the outermost call returns; the outermost call returns the transition
    /// for its own trigger. When a queued trigger is unhandled or faults, the exception propagates out of the
    /// outermost call, with the state settled as described above, and the triggers still queued behind it are
    /// discarded. When that trigger came from a source connected with <see cref="FireFrom(IObservable{TTrigger})" />
    /// and <see cref="Errors" /> has a subscriber, the failure is notified there instead. A guard or a destination
    /// function that fires a trigger throws <see cref="InvalidOperationException" />.
    /// </para>
    /// </remarks>
    /// <param name="trigger">The trigger to fire.</param>
    /// <returns>
    /// The transition the trigger caused, the blocked result, or a result of kind
    /// <see cref="TransitionKind.Queued" /> when the trigger was fired from inside an action or a subscriber.
    /// </returns>
    /// <exception cref="ArgumentNullException"><paramref name="trigger" /> is <see langword="null" />.</exception>
    /// <exception cref="ArgumentException">
    /// The machine declares a payload type for the trigger, so it must be fired with a payload. The state is
    /// unchanged.
    /// </exception>
    /// <exception cref="InvalidOperationException">
    /// The current state has no registration for the trigger, one of the trigger's guards there or an action that would run is
    /// async, a destination function returned <see langword="null" /> or a state missing from its possible destinations, the call
    /// was made from a guard or a destination function, or another thread is firing or evaluating a trigger on this machine. The
    /// trigger that failed leaves the state unchanged; when it was queued from an action, what the triggers before it did stays.
    /// </exception>
    /// <exception cref="ObjectDisposedException">The machine is disposed.</exception>
    public Transition<TState, TTrigger> Fire(TTrigger trigger)
    {
        ArgumentNullException.ThrowIfNull(trigger);

        ThrowIfDisposed();
        ThrowIfPayloadTypeDiffers(trigger, null, "was fired", "Fire it");

        return FireTrigger(trigger, null);
    }

    /// <summary>
    /// Fires a trigger with its payload in the current state, and returns what happened. The first call that
    /// passes the argument checks closes the configuration. The payload is checked before any guard runs; then
    /// the firing proceeds as <see cref="Fire(TTrigger)" /> describes, including queuing when it is called from
    /// inside an action or a subscriber, and every payload-aware guard, action and destination function receives the payload.
    /// </summary>
    /// <typeparam name="TPayload">The type of the trigger's payload.</typeparam>
    /// <param name="trigger">The trigger, as the descriptor <see cref="SetTriggerPayload{TPayload}(TTrigger)" /> returned.</param>
    /// <param name="payload">The payload.</param>
    /// <returns>
    /// The transition the trigger caused, the blocked result, or a result of kind
    /// <see cref="TransitionKind.Queued" /> when the trigger was fired from inside an action or a subscriber;
    /// each carries the payload.
    /// </returns>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="trigger" /> or <paramref name="payload" /> is <see langword="null" />.
    /// </exception>
    /// <exception cref="ArgumentException">
    /// The machine does not declare <typeparamref name="TPayload" /> as the trigger's payload type. The state is
    /// unchanged.
    /// </exception>
    /// <exception cref="InvalidOperationException">
    /// The current state has no registration for the trigger, one of the trigger's guards there or an action that would run is
    /// async, a destination function returned <see langword="null" /> or a state missing from its possible destinations, the call
    /// was made from a guard or a destination function, or another thread is firing or evaluating a trigger on this machine. The
    /// trigger that failed leaves the state unchanged; when it was queued from an action, what the triggers before it did stays.
    /// </exception>
    /// <exception cref="ObjectDisposedException">The machine is disposed.</exception>
    public Transition<TState, TTrigger> Fire<TPayload>(TriggerWithPayload<TTrigger, TPayload> trigger, TPayload payload)
        where TPayload : notnull
    {
        ArgumentNullException.ThrowIfNull(trigger);
        ArgumentNullException.ThrowIfNull(payload);

        ThrowIfDisposed();
        ThrowIfPayloadTypeDiffers(trigger.Trigger, typeof(TPayload), "was fired", "Fire it");

        return FireTrigger(trigger.Trigger, payload);
    }

    /// <summary>
    /// Connects an observable of triggers: each trigger the source emits is fired as <see cref="Fire(TTrigger)" />
    /// would fire it.
    /// </summary>
    /// <remarks>
    /// <para>
    /// The machine subscribes to the source at once. Each trigger is processed on the thread that emits it, before
    /// the source continues, and in the order the source emits; one emitted from inside an action or a subscriber is
    /// queued. There is no caller to return a result to, so the machine's streams show it: the transitions, and a blocked
    /// trigger on <see cref="Blocked" />. Connecting leaves the configuration open; the first trigger closes it.
    /// </para>
    /// <para>
    /// Several sources can feed one machine, and each is disposed on its own. Disposing the result while one of its
    /// triggers is being processed lets that trigger, and what it queued, finish. Disposing the machine ends every input.
    /// The machine does not serialise its sources: a trigger that arrives while another thread is firing a trigger or
    /// evaluating triggers fails, as an overlapping call to <see cref="Fire(TTrigger)" /> does.
    /// </para>
    /// <para>
    /// A trigger that fails is notified on <see cref="Errors" />, and the input stays connected. While
    /// <see cref="Errors" /> has no subscriber, the exception is thrown back into the source instead, and most sources
    /// then stop; when the failed trigger was queued, it is thrown from the outermost call. A <see langword="null" />
    /// trigger is always thrown back. When a source throws while it is being subscribed to, the exception leaves this
    /// method and that input ends.
    /// </para>
    /// <para>
    /// When the source fails, its error is thrown, with its original stack trace, on the thread that raised it, and
    /// that input ends. When the source completes, the input ends silently. To observe or recover from an error,
    /// use the operators of System.Reactive on the source before connecting it:
    /// </para>
    /// <code>
    /// machine.FireFrom(source.Do(_ =&gt; { }, error =&gt; Log(error)));   // log the error, which is still thrown
    /// machine.FireFrom(source.Catch(fallbackSource));                 // continue with another source
    /// machine.FireFrom(source.Retry(3));                              // subscribe again, three attempts in all
    /// </code>
    /// </remarks>
    /// <param name="source">The source of triggers.</param>
    /// <returns>The connection. Disposing it stops this input only.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="source" /> is <see langword="null" />.</exception>
    /// <exception cref="ObjectDisposedException">The machine is disposed.</exception>
    public IDisposable FireFrom(IObservable<TTrigger> source)
    {
        ArgumentNullException.ThrowIfNull(source);

        ThrowIfDisposed();

        return Connect(source, trigger => FireInputTrigger(trigger, null, null));
    }

    /// <summary>
    /// Connects an observable of payloads: the trigger is fired with each payload the source emits, as
    /// <see cref="Fire{TPayload}(TriggerWithPayload{TTrigger, TPayload}, TPayload)" /> would fire it.
    /// </summary>
    /// <remarks>
    /// The input behaves as <see cref="FireFrom(IObservable{TTrigger})" /> describes. The payload type is checked
    /// when the source is connected, before the machine subscribes to it.
    /// </remarks>
    /// <typeparam name="TPayload">The type of the trigger's payload.</typeparam>
    /// <param name="trigger">The trigger, as the descriptor <see cref="SetTriggerPayload{TPayload}(TTrigger)" /> returned.</param>
    /// <param name="payloads">The source of payloads.</param>
    /// <returns>The connection. Disposing it stops this input only.</returns>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="trigger" /> or <paramref name="payloads" /> is <see langword="null" />.
    /// </exception>
    /// <exception cref="ArgumentException">
    /// The machine does not declare <typeparamref name="TPayload" /> as the trigger's payload type.
    /// </exception>
    /// <exception cref="ObjectDisposedException">The machine is disposed.</exception>
    public IDisposable FireFrom<TPayload>(TriggerWithPayload<TTrigger, TPayload> trigger, IObservable<TPayload> payloads)
        where TPayload : notnull
    {
        ArgumentNullException.ThrowIfNull(trigger);
        ArgumentNullException.ThrowIfNull(payloads);

        ThrowIfDisposed();
        ThrowIfPayloadTypeDiffers(trigger.Trigger, typeof(TPayload), "was connected to an observable", "Connect it");

        return Connect(payloads, payload => FireInputTrigger(trigger.Trigger, payload, typeof(TPayload)));
    }

    /// <summary>
    /// Says what the machine would do with each trigger the current state has a registration for, without firing
    /// any, in the order the state first registered them.
    /// </summary>
    /// <remarks>
    /// Guards run afresh on every call, so a guard with side effects repeats them. No action or destination function
    /// runs, the state does not change, no stream is notified and configuration stays open. A trigger with a payload
    /// type is evaluated without its payload, as <see cref="EvaluateTrigger(TTrigger)" /> describes. An exception
    /// thrown by a guard propagates unchanged. An action or a subscriber may call this, and the answer is for the state at
    /// that moment; a guard or a destination function may not. When a guard is async, use <see cref="EvaluateTriggersAsync" />.
    /// </remarks>
    /// <returns>One evaluation for each trigger; empty when the state has no registrations.</returns>
    /// <exception cref="InvalidOperationException">
    /// A guard of any trigger the state has a registration for is async, the call was made from a guard or a destination
    /// function, another thread is firing or evaluating a trigger, or an async firing or query has not finished.
    /// </exception>
    /// <exception cref="ObjectDisposedException">The machine is disposed.</exception>
    public IReadOnlyList<TriggerEvaluation<TTrigger>> EvaluateTriggers()
    {
        ThrowIfDisposed();

        var isOutermost = TryStartQuery(isAsync: false, out var query);

        try
        {
            return EvaluateAll();
        }
        finally
        {
            EndQuery(isOutermost, query);
        }
    }

    /// <summary>
    /// Describes what the machine was configured to do: its initial state, its states with their transitions and
    /// actions, and its triggers. The result is a read-only snapshot. Machines are not created from it.
    /// </summary>
    /// <remarks>
    /// No guard, action or destination function runs, configuration stays open, and the current state is not included.
    /// Once configuration has closed, it can be called from anywhere, on any thread. Before that, it must not be called
    /// while another thread is configuring the machine.
    /// </remarks>
    /// <returns>The machine's definition.</returns>
    /// <exception cref="ObjectDisposedException">The machine is disposed.</exception>
    public StateMachineDefinition<TState, TTrigger> GetDefinition()
    {
        ThrowIfDisposed();

        return new StateMachineDefinition<TState, TTrigger>(_initialState, [.. _namedStates.Values.Select(CreateStateDefinition)],
            [.. _namedTriggers.Values.Select(CreateTriggerDefinition)]);
    }

    /// <summary>
    /// Says whether the machine is in a state. Prefer it to comparing <see cref="State" />: it is the form that stays right
    /// once states can be nested.
    /// </summary>
    /// <remarks>
    /// No guard runs, so this can be called from anywhere, a guard included. As with <see cref="State" />, a call that
    /// overlaps a firing on another thread is not detected.
    /// </remarks>
    /// <param name="state">The state to ask about. It need not be one the machine knows.</param>
    /// <returns><see langword="true" /> when the state is the current one.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="state" /> is <see langword="null" />.</exception>
    /// <exception cref="ObjectDisposedException">The machine is disposed.</exception>
    public bool IsInState(TState state)
    {
        ArgumentNullException.ThrowIfNull(state);

        return EqualityComparer<TState>.Default.Equals(State, state);
    }

    /// <summary>
    /// Says what the machine would do with a trigger in its current state, without firing it.
    /// </summary>
    /// <remarks>
    /// The guards run as <see cref="EvaluateTriggers" /> describes. When the trigger has a payload type, the guards that
    /// need the payload are skipped: the status is <see cref="TriggerStatus.DependsOnPayload" /> when one of them would
    /// decide. To include them, use
    /// <see cref="EvaluateTrigger{TPayload}(TriggerWithPayload{TTrigger, TPayload}, TPayload)" />. An action or a subscriber
    /// may call this; a guard or a destination function may not.
    /// </remarks>
    /// <param name="trigger">The trigger to evaluate.</param>
    /// <returns>The evaluation. Its status is <see cref="TriggerStatus.Unhandled" /> when the state does not register the trigger.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="trigger" /> is <see langword="null" />.</exception>
    /// <exception cref="InvalidOperationException">
    /// One of the trigger's guards in the current state is async, the call was made from a guard or a destination function,
    /// another thread is firing or evaluating a trigger, or an async firing or query has not finished.
    /// </exception>
    /// <exception cref="ObjectDisposedException">The machine is disposed.</exception>
    public TriggerEvaluation<TTrigger> EvaluateTrigger(TTrigger trigger)
    {
        ArgumentNullException.ThrowIfNull(trigger);

        ThrowIfDisposed();

        return RunQuery(trigger, null);
    }

    /// <summary>
    /// Says what the machine would do with a trigger and its payload in its current state, without firing it.
    /// </summary>
    /// <remarks>
    /// The guards run as <see cref="EvaluateTriggers" /> describes, and those that need the payload receive it. An action or
    /// a subscriber may call this; a guard or a destination function may not.
    /// </remarks>
    /// <typeparam name="TPayload">The type of the trigger's payload.</typeparam>
    /// <param name="trigger">The descriptor <see cref="SetTriggerPayload{TPayload}(TTrigger)" /> returned for the trigger.</param>
    /// <param name="payload">The payload to evaluate the trigger with.</param>
    /// <returns>The evaluation. Its status is <see cref="TriggerStatus.Unhandled" /> when the state does not register the trigger.</returns>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="trigger" /> or <paramref name="payload" /> is <see langword="null" />.
    /// </exception>
    /// <exception cref="ArgumentException">The trigger has a different payload type on this machine, or none.</exception>
    /// <exception cref="InvalidOperationException">
    /// One of the trigger's guards in the current state is async, the call was made from a guard or a destination function,
    /// another thread is firing or evaluating a trigger, or an async firing or query has not finished.
    /// </exception>
    /// <exception cref="ObjectDisposedException">The machine is disposed.</exception>
    public TriggerEvaluation<TTrigger> EvaluateTrigger<TPayload>(TriggerWithPayload<TTrigger, TPayload> trigger, TPayload payload)
        where TPayload : notnull
    {
        ArgumentNullException.ThrowIfNull(trigger);
        ArgumentNullException.ThrowIfNull(payload);

        ThrowIfDisposed();
        ThrowIfPayloadTypeDiffers(trigger.Trigger, typeof(TPayload), "was evaluated", "Evaluate it");

        return RunQuery(trigger.Trigger, payload);
    }

    /// <summary>
    /// Disposes the machine: ends every input connected with <see cref="FireFrom(IObservable{TTrigger})" />, and completes
    /// every stream. Every subscriber receives <see cref="IObserver{T}.OnCompleted" />, and nothing after it.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Disposing never throws, and disposing again does nothing. It is safe from any thread. Called while a trigger is
    /// being fired, from an action, a subscriber or another thread, it returns at once and takes effect when that
    /// trigger finishes, <see cref="TransitionCompleted" /> included; the triggers still queued are discarded. The
    /// streams then complete on the thread that is firing. Called while triggers are being evaluated, it takes effect
    /// when the evaluation finishes.
    /// </para>
    /// <para>
    /// An exception thrown by a subscriber while it completes is ignored, and the remaining subscribers still complete.
    /// That includes a handler that an operator such as <c>Buffer</c> or <c>ToList</c> calls on completion, so such a
    /// handler catches its own failures. An exception thrown by a source while it is unsubscribed is ignored too.
    /// </para>
    /// <para>
    /// Afterwards firing or evaluating a trigger, connecting a source, configuring the machine, reading its definition or
    /// <see cref="State" />, and subscribing to a stream throw <see cref="ObjectDisposedException" />.
    /// </para>
    /// </remarks>
    public void Dispose()
    {
        _isDisposeRequested = true;

        CompleteDisposalUnlessHeld();
    }

    /// <summary>
    /// Throws when a registration names a trigger with a payload type the machine does not declare for it.
    /// </summary>
    /// <param name="trigger">The trigger the registration names.</param>
    /// <param name="payloadType">The payload type the registration expects.</param>
    /// <param name="state">The state being configured.</param>
    internal void ThrowIfPayloadTypeIsNotDeclared(TTrigger trigger, Type payloadType, TState state)
    {
        ThrowIfPayloadTypeDiffers(trigger, payloadType, $"is registered in state '{state}'", "Register it");
    }

    /// <summary>
    /// Throws when the configuration is closed, or a query is running guards that a change could affect.
    /// </summary>
    /// <param name="state">The state whose configuration was being changed.</param>
    /// <exception cref="InvalidOperationException">The configuration is closed, or a query is running.</exception>
    internal void ThrowIfCannotConfigure(TState state)
    {
        if (_isConfigurationClosed)
        {
            throw new InvalidOperationException(
                $"State '{state}' cannot be configured: configuration closed when the first trigger was fired. " +
                "Configure every state before firing.");
        }

        if (IsQueryRunning())
        {
            throw new InvalidOperationException(
                $"State '{state}' cannot be configured while a query is evaluating triggers. " +
                "Configure it before the query or after it.");
        }
    }

    /// <summary>
    /// Records the names a registration uses, so that the machine's definition lists each in the order it was first named.
    /// </summary>
    /// <param name="trigger">The trigger that was registered.</param>
    /// <param name="destinations">The states the registration can lead to.</param>
    internal void RecordNames(TTrigger trigger, IReadOnlyList<TState> destinations)
    {
        _namedTriggers.Add(trigger);

        foreach (var destination in destinations)
        {
            _namedStates.Add(destination);
        }
    }

    /// <summary>
    /// Records that a guard of this machine is async, which rules out the stream that runs guards without waiting.
    /// </summary>
    /// <param name="trigger">The trigger the guard is for.</param>
    /// <param name="state">The state being configured.</param>
    /// <exception cref="InvalidOperationException"><see cref="TriggerEvaluations" /> has a subscriber.</exception>
    internal void RecordAsyncGuard(TTrigger trigger, TState state)
    {
        if (_triggerEvaluations.HasSubscribers)
        {
            throw new InvalidOperationException(
                $"Trigger '{trigger}' cannot have an async guard in state '{state}' while TriggerEvaluations has a subscriber: " +
                "the stream runs guards without waiting for them. " +
                "End the subscription, and call EvaluateTriggersAsync after FireAsync instead.");
        }

        _hasAsyncGuards = true;
    }

    private StateDefinition<TState, TTrigger> CreateStateDefinition(TState state)
    {
        return _configurations.TryGetValue(state, out var configuration)
            ? configuration.CreateDefinition()
            : new StateDefinition<TState, TTrigger>(state, [], [], []);
    }

    private TriggerDefinition<TTrigger> CreateTriggerDefinition(TTrigger trigger)
    {
        return new TriggerDefinition<TTrigger>(trigger, _payloadTypes.GetValueOrDefault(trigger));
    }

    // Asked only while configuration is open, when nothing but a query can hold the machine for long. The thread that
    // holds it is running a guard when it is deciding.
    private bool IsQueryRunning()
    {
        var activeThreadId = Volatile.Read(ref _activeThreadId);

        // An async query does nothing but run guards, so any call that meets one is from a guard or from outside it.
        return activeThreadId == AsyncQueryId ||
            (activeThreadId > 0 && (activeThreadId != Environment.CurrentManagedThreadId || _isDeciding));
    }

    private TriggerInput<TElement> Connect<TElement>(IObservable<TElement> source, Action<TElement> fire)
    {
        var input = new TriggerInput<TElement>(_inputs, fire);
        input.Connect(source);

        return input;
    }

    private Transition<TState, TTrigger> FireTrigger(TTrigger trigger, object? payload)
    {
        if (!TryStartFiring(trigger, payload, isInput: false, isAsync: false, CancellationToken.None))
        {
            return CreateQueuedTransition(trigger, payload);
        }

        try
        {
            var transition = RunTrigger(trigger, payload, CancellationToken.None);
            RunQueuedTriggers(isInputOutermost: false);

            return transition;
        }
        finally
        {
            ReleaseMachine();
        }
    }

    private Transition<TState, TTrigger> CreateQueuedTransition(TTrigger trigger, object? payload)
    {
        // Read once and from the stream, because work that an async firing started can be here while the firing commits a state.
        var state = _states.Current;

        return new Transition<TState, TTrigger>(state, state, trigger, TransitionKind.Queued, payload, []);
    }

    // Fires a trigger from a connected source, which has no caller to return a result or throw an exception to.
    private void FireInputTrigger(TTrigger trigger, object? payload, Type? payloadType)
    {
        // An error cannot carry a null trigger, so this one always reaches the source.
        ArgumentNullException.ThrowIfNull(trigger);

        try
        {
            ThrowIfPayloadIsRejected(trigger, payload, payloadType);

            if (!TryStartFiring(trigger, payload, isInput: true, isAsync: false, CancellationToken.None))
            {
                return;
            }
        }
        catch (Exception exception) when (_isDisposed || exception is ObjectDisposedException)
        {
            // The machine was disposed on another thread after the source emitted this element, so the input has ended.
            return;
        }
        catch (Exception exception)
        {
            if (!TryReportFailure(trigger, payload, exception))
            {
                throw;
            }

            return;
        }

        // Outside the try above, so an exception thrown by a subscriber to the errors is not reported as another.
        try
        {
            RunInputTrigger(trigger, payload, CancellationToken.None);
            RunQueuedTriggers(isInputOutermost: true);
        }
        finally
        {
            ReleaseMachine();
        }
    }

    private void ThrowIfPayloadIsRejected(TTrigger trigger, object? payload, Type? payloadType)
    {
        if (payloadType is not null)
        {
            ArgumentNullException.ThrowIfNull(payload);
        }

        ThrowIfPayloadTypeDiffers(trigger, payloadType, "was fired", "Fire it");
    }

    // Returns false when the call was made from inside a firing: the trigger is then queued.
    private bool TryStartFiring(TTrigger trigger, object? payload, bool isInput, bool isAsync, CancellationToken cancellationToken)
    {
        var currentThreadId = Environment.CurrentManagedThreadId;
        var holderId = isAsync ? AsyncFiringId : currentThreadId;
        var activeThreadId = HoldMachine(holderId);
        var spinner = new SpinWait();

        while (activeThreadId is AsyncFiringId or AsyncQueryId)
        {
            if (TryQueueInAsyncFiring(trigger, payload, isInput, cancellationToken))
            {
                return false;
            }

            // That firing takes no more triggers and is about to release the machine, so this is an ordinary call. The same
            // goes for a query that has finished.
            spinner.SpinOnce();
            activeThreadId = HoldMachine(holderId);
        }

        if (activeThreadId != 0)
        {
            QueueTrigger(trigger, payload, isInput, activeThreadId == currentThreadId, cancellationToken);

            return false;
        }

        _isConfigurationClosed = true;

        return true;
    }

    // Returns false when the call was made from inside a firing: the query then runs inside that firing.
    //
    // The query is null unless an async firing has to know of it, or it is an async query that holds the machine. Whatever
    // this returns, the caller ends the query with EndQuery.
    private bool TryStartQuery(bool isAsync, out object? query)
    {
        var currentThreadId = Environment.CurrentManagedThreadId;
        var holderId = isAsync ? AsyncQueryId : currentThreadId;
        var activeThreadId = HoldMachine(holderId);
        var spinner = new SpinWait();

        while (activeThreadId is AsyncFiringId or AsyncQueryId)
        {
            if (TryStartQueryInAsyncFiring(isAsync, out query))
            {
                return false;
            }

            // That firing or query has finished and is about to release the machine.
            spinner.SpinOnce();
            activeThreadId = HoldMachine(holderId);
        }

        if (activeThreadId == 0)
        {
            query = isAsync ? StartOutermostAsyncQuery() : null;

            return true;
        }

        query = null;

        if (activeThreadId != currentThreadId)
        {
            throw new InvalidOperationException(
                "Triggers cannot be evaluated: another thread is firing a trigger or running a query on this machine. " +
                "The calls must not overlap; serialise them.");
        }

        if (_isDeciding)
        {
            throw CreateQueryWhileDecidingException();
        }

        return false;
    }

    private static InvalidOperationException CreateQueryWhileDecidingException()
    {
        return new InvalidOperationException(
            "Triggers cannot be evaluated from a guard or a destination function: they decide what a trigger does " +
            "and must not ask about one. Evaluate triggers from an action or a subscriber.");
    }

    private void EndQuery(bool isOutermost, object? query)
    {
        if (query is not null)
        {
            EndQueryInAsyncCall(isOutermost, query);
        }

        if (isOutermost)
        {
            ReleaseMachine();
        }
    }

    // Returns 0 when the caller now holds the machine and must release it, or else the id of the thread that does, or
    // AsyncFiringId when an async firing does, or AsyncQueryId when an async query does. The caller passes the id to hold it by.
    private int HoldMachine(int holderId)
    {
        var activeThreadId = Interlocked.CompareExchange(ref _activeThreadId, holderId, 0);

        if (activeThreadId != 0)
        {
            // The other thread may be disposing the machine rather than firing.
            ObjectDisposedException.ThrowIf(_isDisposed || activeThreadId == DisposingThreadId, typeof(StateMachine<,>));

            return activeThreadId;
        }

        if (_isDisposeRequested)
        {
            // Another thread asked for disposal since the caller checked, so this one completes it if need be.
            ReleaseMachine();
            ThrowIfDisposed();
        }

        return 0;
    }

    private void ReleaseMachine()
    {
        // A failure discards the triggers still queued, and the machine accepts the next call. The deciding
        // flag needs no reset here: FindApplicableRegistration and SelectDestination clear it themselves, even
        // when a guard or a destination function throws.
        _queuedTriggers.Clear();

        if (_isDisposeRequested)
        {
            CompleteDisposal();
        }

        // A full fence, because disposal can be requested after the check above. This thread releases the machine and then
        // looks for a request; the disposing thread makes its request and then looks for a holder. One of them sees the other.
        Interlocked.Exchange(ref _activeThreadId, 0);

        if (_isDisposeRequested && !_isDisposed)
        {
            CompleteDisposalUnlessHeld();
        }
    }

    // While a trigger is being fired or a query is running this does nothing, because the thread that holds the machine
    // completes the disposal when it finishes.
    private void CompleteDisposalUnlessHeld()
    {
        if (Interlocked.CompareExchange(ref _activeThreadId, DisposingThreadId, 0) == 0)
        {
            ReleaseMachine();
        }
    }

    // Runs only on the thread that holds the firing, so it cannot run twice at once or overlap a transition.
    private void CompleteDisposal()
    {
        if (_isDisposed)
        {
            return;
        }

        // Set first, so a source or a subscriber that calls the machine while it ends finds it disposed.
        _isDisposed = true;

        _inputs.EndAll();

        _states.Complete();
        _transitioned.Complete();
        _transitionCompleted.Complete();
        _blocked.Complete();
        _errors.Complete();
        _triggerEvaluations.Complete();
    }

    private void ThrowIfDisposed()
    {
        ObjectDisposedException.ThrowIf(_isDisposed, typeof(StateMachine<,>));
    }

    private void RunQueuedTriggers(bool isInputOutermost)
    {
        // A loop, not recursion: a trigger fired from an action is queued, so a chain of any length keeps the
        // stack at one firing.
        while (!_isDisposeRequested && _queuedTriggers.TryDequeue(out var queued))
        {
            // A trigger queued by a call to Fire has a caller to throw to only when the outermost call is a Fire.
            if (isInputOutermost || queued.IsInput)
            {
                RunInputTrigger(queued.Trigger, queued.Payload, queued.CancellationToken);
            }
            else
            {
                RunTrigger(queued.Trigger, queued.Payload, queued.CancellationToken);
            }
        }
    }

    private void RunInputTrigger(TTrigger trigger, object? payload, CancellationToken cancellationToken)
    {
        try
        {
            RunTrigger(trigger, payload, cancellationToken);
        }
        catch (Exception exception)
        {
            // Discarded before the failure is reported, so a trigger fired from that notification is kept and runs.
            _queuedTriggers.Clear();

            if (!TryReportFailure(trigger, payload, exception))
            {
                throw;
            }
        }
    }

    private bool TryReportFailure(TTrigger trigger, object? payload, Exception exception)
    {
        // Read from the stream, because another thread may be committing a state while this one reports a failure.
        var error = new StateMachineError<TState, TTrigger>(trigger, payload, _states.Current, exception);

        return _errors.TryNotify(error);
    }

    private void QueueTrigger(TTrigger trigger, object? payload, bool isInput, bool isFiringThread, CancellationToken cancellationToken)
    {
        if (!isFiringThread)
        {
            throw new InvalidOperationException(
                $"Trigger '{trigger}' cannot be fired: another thread is firing a trigger or running a query on this machine. " +
                "The calls must not overlap; serialise them.");
        }

        EnqueueUnlessDeciding(trigger, payload, isInput, cancellationToken);
    }

    private void EnqueueUnlessDeciding(TTrigger trigger, object? payload, bool isInput, CancellationToken cancellationToken)
    {
        ThrowIfAQueryIsEvaluating(trigger);

        if (_isDeciding)
        {
            throw CreateFireWhileDecidingException(trigger);
        }

        _queuedTriggers.Enqueue((trigger, payload, isInput, cancellationToken));
    }

    private static InvalidOperationException CreateFireWhileDecidingException(TTrigger trigger)
    {
        return new InvalidOperationException(
            $"Trigger '{trigger}' cannot be fired from a guard or a destination function: they decide what a trigger does " +
            "and must not fire one. Fire it from an action, where it is queued.");
    }

    private Subscription<IReadOnlyList<TriggerEvaluation<TTrigger>>> SubscribeToTriggerEvaluations(
        IObserver<IReadOnlyList<TriggerEvaluation<TTrigger>>> observer)
    {
        ThrowIfDisposed();

        if (_hasAsyncGuards)
        {
            throw new InvalidOperationException(
                "TriggerEvaluations cannot be subscribed to: this machine has an async guard, " +
                "and the stream runs guards without waiting for them. Call EvaluateTriggersAsync after FireAsync instead.");
        }

        var isOutermost = TryStartQuery(isAsync: false, out var query);

        try
        {
            var evaluations = EvaluateAll();

            // The guards have finished, so the observer may ask about a trigger or fire one.
            StopEvaluating(query);

            var subscription = _triggerEvaluations.Add(observer);

            try
            {
                subscription.Notify(evaluations);

                // Inside a firing, a trigger the observer fired waits for that firing's own queue.
                if (isOutermost)
                {
                    RunTriggersQueuedByAnObserver();
                }
            }
            catch
            {
                // The caller receives the exception instead of the subscription, so nobody else could end it.
                subscription.Dispose();

                throw;
            }

            return subscription;
        }
        finally
        {
            EndQuery(isOutermost, query);
        }
    }

    // Queued rather than run at once, so that the observer finishes with its first list before it receives the next.
    private void RunTriggersQueuedByAnObserver()
    {
        if (_queuedTriggers.Count > 0)
        {
            _isConfigurationClosed = true;
            RunQueuedTriggers(isInputOutermost: false);
        }
    }

    // Runs guards, so it costs nothing unless somebody is subscribed.
    private void NotifyTriggerEvaluations()
    {
        if (_triggerEvaluations.HasSubscribers && !_isDisposeRequested)
        {
            _triggerEvaluations.Notify(EvaluateAll());
        }
    }

    // The caller holds the machine.
    private ReadOnlyCollection<TriggerEvaluation<TTrigger>> EvaluateAll()
    {
        if (FindCurrentConfigurationOrDefault() is not { } configuration)
        {
            return ReadOnlyCollection<TriggerEvaluation<TTrigger>>.Empty;
        }

        if (_hasAsyncGuards)
        {
            ThrowIfAGuardIsAsync(configuration);
        }

        var evaluations = new List<TriggerEvaluation<TTrigger>>();

        foreach (var trigger in configuration.RegisteredTriggers)
        {
            evaluations.Add(Evaluate(configuration, trigger, null));
        }

        return evaluations.AsReadOnly();
    }

    // Read once for each query and from the stream, because work that an async firing started can ask while the firing commits a
    // state.
    private StateConfiguration<TState, TTrigger>? FindCurrentConfigurationOrDefault()
    {
        return _configurations.GetValueOrDefault(_states.Current);
    }

    // Asked before the first guard, so that a refused query has run none.
    private static void ThrowIfAGuardIsAsync(StateConfiguration<TState, TTrigger> configuration)
    {
        foreach (var trigger in configuration.RegisteredTriggers)
        {
            if (configuration.FindRegistrationsOrDefault(trigger) is { HasAsyncGuards: true })
            {
                throw CreateNeedsWaitingException(trigger, configuration.State, nameof(EvaluateTriggers));
            }
        }
    }

    private static InvalidOperationException CreateNeedsWaitingException(TTrigger trigger, TState state, string query)
    {
        return new InvalidOperationException(
            $"Trigger '{trigger}' cannot be evaluated without waiting in state '{state}': one of its guards is async. " +
            $"Use {query}Async instead.");
    }

    private TriggerEvaluation<TTrigger> RunQuery(TTrigger trigger, object? payload)
    {
        var isOutermost = TryStartQuery(isAsync: false, out var query);

        try
        {
            return Evaluate(FindCurrentConfigurationOrDefault(), trigger, payload);
        }
        finally
        {
            EndQuery(isOutermost, query);
        }
    }

    // A null payload means that none was given, which is allowed here although the trigger could not be fired without it.
    private TriggerEvaluation<TTrigger> Evaluate(StateConfiguration<TState, TTrigger>? configuration, TTrigger trigger,
        object? payload)
    {
        if (configuration?.FindRegistrationsOrDefault(trigger) is not { } registrations)
        {
            return new TriggerEvaluation<TTrigger>(trigger, TriggerStatus.Unhandled, []);
        }

        if (registrations.HasAsyncGuards)
        {
            throw CreateNeedsWaitingException(trigger, configuration.State, nameof(EvaluateTrigger));
        }

        var registration = FindApplicableRegistration(registrations, payload, CancellationToken.None, out var failedGuards,
            out var dependsOnPayload);

        return CreateEvaluation(trigger, registration, failedGuards, dependsOnPayload);
    }

    private static TriggerEvaluation<TTrigger> CreateEvaluation(TTrigger trigger, TriggerRegistration<TState, TTrigger>? registration,
        IReadOnlyList<string> failedGuards, bool dependsOnPayload)
    {
        var status = (registration, dependsOnPayload) switch
        {
            (not null, _) => TriggerStatus.Permitted,
            (null, true) => TriggerStatus.DependsOnPayload,
            (null, false) => TriggerStatus.Blocked
        };

        return new TriggerEvaluation<TTrigger>(trigger, status, failedGuards);
    }

    // The token is the one given to FireAsync by the action that queued this trigger. A trigger that Fire or a source fired has none.
    // The JIT would otherwise inline this into its callers, which made a simple transition about a third slower when measured.
    [MethodImpl(MethodImplOptions.NoInlining)]
    private Transition<TState, TTrigger> RunTrigger(TTrigger trigger, object? payload, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var source = State;
        var registrations = GetRegistrations(trigger, source, out var sourceConfiguration);

        // Whether or not the guard would be reached, so that the answer does not depend on what the guards before it say.
        // The same holds for a destination function.
        if (registrations.DecidesAsync)
        {
            throw CreateNeedsAsyncException(trigger, source,
                registrations.HasAsyncGuards ? "one of its guards" : "one of its destination functions");
        }

        var registration = FindApplicableRegistration(registrations, payload, cancellationToken, out var failedGuards, out _);

        if (registration is null)
        {
            return ReportBlocked(trigger, source, payload, failedGuards);
        }

        cancellationToken.ThrowIfCancellationRequested();

        if (registration.Kind is TransitionDefinitionKind.Internal)
        {
            var internalTransition = new Transition<TState, TTrigger>(source, source, trigger, TransitionKind.Internal, payload,
                failedGuards);

            if (registration.TransitionAction is { AsyncAction: not null })
            {
                throw CreateNeedsAsyncException(internalTransition.Trigger, internalTransition.Source, "its internal action");
            }

            registration.TransitionAction?.Action?.Invoke(internalTransition);
            NotifyTriggerEvaluations();

            return internalTransition;
        }

        var destination = SelectDestination(registration, source, payload);

        cancellationToken.ThrowIfCancellationRequested();

        var transition = CreateTransition(registration, trigger, source, destination, payload, failedGuards);

        // Configuration is closed, so what is looked up here still holds after the commit.
        _configurations.TryGetValue(destination, out var destinationConfiguration);

        // Every firing asks this, so only three flags are read when nothing is async.
        if (sourceConfiguration.HasAsyncExitActions || registration.TransitionAction is { AsyncAction: not null } ||
            destinationConfiguration is { HasAsyncEntryActions: true })
        {
            ThrowIfAnActionIsAsync(transition, registration, sourceConfiguration, destinationConfiguration);
        }

        sourceConfiguration.RunExitActions(transition, cancellationToken);
        cancellationToken.ThrowIfCancellationRequested();
        registration.TransitionAction?.Action?.Invoke(transition);

        // The last check. Once the state has changed, only an action can stop the rest.
        cancellationToken.ThrowIfCancellationRequested();
        Commit(transition);

        destinationConfiguration?.RunEntryActions(transition);

        _transitionCompleted.Notify(transition);
        NotifyTriggerEvaluations();

        return transition;
    }

    private TriggerRegistrations<TState, TTrigger> GetRegistrations(TTrigger trigger, TState source,
        out StateConfiguration<TState, TTrigger> configuration)
    {
        if (_configurations.TryGetValue(source, out var sourceConfiguration) &&
            sourceConfiguration.FindRegistrationsOrDefault(trigger) is { } registrations)
        {
            configuration = sourceConfiguration;

            return registrations;
        }

        throw new InvalidOperationException(
            $"Trigger '{trigger}' is not handled in state '{source}': the state has no registration for it. " +
            $"Permit it with Configure({source}).Permit({trigger}, destination), or another registration for the trigger.");
    }

    private Transition<TState, TTrigger> ReportBlocked(TTrigger trigger, TState source, object? payload,
        IReadOnlyList<string> failedGuards)
    {
        var blockedTransition = new Transition<TState, TTrigger>(source, source, trigger, TransitionKind.Blocked, payload,
            failedGuards);

        _blocked.Notify(blockedTransition);

        return blockedTransition;
    }

    // Checks the destination first, because a function may have selected one the machine cannot move to.
    private static Transition<TState, TTrigger> CreateTransition(TriggerRegistration<TState, TTrigger> registration, TTrigger trigger,
        TState source, TState destination, object? payload, IReadOnlyList<string> failedGuards)
    {
        if (destination is null)
        {
            throw new InvalidOperationException(
                $"Trigger '{trigger}' cannot leave state '{source}': its destination function returned null. " +
                "Return a state from the function, or guard the registration with PermitDynamicIf so the trigger is blocked " +
                "when there is no destination.");
        }

        if (registration is { IsDynamic: true, Destinations: { Count: > 0 } possibleDestinations } &&
            !possibleDestinations.Contains(destination))
        {
            throw new InvalidOperationException(
                $"Trigger '{trigger}' cannot leave state '{source}': its destination function returned '{destination}', " +
                $"which is not one of its possible destinations. Add '{destination}' to possibleDestinations, or correct the function.");
        }

        var kind = EqualityComparer<TState>.Default.Equals(destination, source) ? TransitionKind.Reentered : TransitionKind.Transitioned;

        return new Transition<TState, TTrigger>(source, destination, trigger, kind, payload, failedGuards);
    }

    // Asked before the first action, so that refusing the trigger leaves nothing half done. What the configuration says decides,
    // whether or not the action would have to wait.
    private static void ThrowIfAnActionIsAsync(Transition<TState, TTrigger> transition,
        TriggerRegistration<TState, TTrigger> registration, StateConfiguration<TState, TTrigger> sourceConfiguration,
        StateConfiguration<TState, TTrigger>? destinationConfiguration)
    {
        if (sourceConfiguration.HasAsyncExitActions)
        {
            throw CreateNeedsAsyncException(transition.Trigger, transition.Source, $"an exit action of state '{transition.Source}'");
        }

        if (registration.TransitionAction is { AsyncAction: not null })
        {
            throw CreateNeedsAsyncException(transition.Trigger, transition.Source, "its transition action");
        }

        if (destinationConfiguration is not null && destinationConfiguration.RunsAsyncEntryActionsFor(transition.Trigger))
        {
            throw CreateNeedsAsyncException(transition.Trigger, transition.Source, $"an entry action of state '{transition.Destination}'");
        }
    }

    private static InvalidOperationException CreateNeedsAsyncException(TTrigger trigger, TState source, string asyncWork)
    {
        return new InvalidOperationException(
            $"Trigger '{trigger}' needs async work in state '{source}', so Fire cannot run it: " +
            $"{asyncWork} is async. " +
            "No action has run and the state is unchanged. Use FireAsync instead.");
    }

    // Moves the machine to the destination, and notifies the streams that report the move.
    private void Commit(Transition<TState, TTrigger> transition)
    {
        State = transition.Destination;
        var stateSubscribers = _states.Commit(transition.Destination);

        _transitioned.Notify(transition);

        if (transition.Kind is TransitionKind.Transitioned)
        {
            SubscriptionList<TState>.Notify(stateSubscribers, transition.Destination);
        }
    }

    // Guards decide whether a trigger applies, so a Fire from inside one throws rather than queues; the flag marks
    // that window and is cleared however the guards finish. Without guards there is no such window, and work that an async
    // firing started can still queue a trigger.
    private TriggerRegistration<TState, TTrigger>? FindApplicableRegistration(TriggerRegistrations<TState, TTrigger> registrations,
        object? payload, CancellationToken cancellationToken, out IReadOnlyList<string> failedGuards, out bool dependsOnPayload)
    {
        _isDeciding = registrations.HasGuards;

        try
        {
            return registrations.FindApplicableRegistrationOrDefault(payload, cancellationToken, out failedGuards, out dependsOnPayload);
        }
        finally
        {
            _isDeciding = false;
        }
    }

    // A destination function decides where a trigger goes, so it is treated as a guard: a Fire from inside it throws.
    private TState SelectDestination(TriggerRegistration<TState, TTrigger> registration, TState source, object? payload)
    {
        _isDeciding = registration.IsDynamic;

        try
        {
            // Only an async destination function leaves this null, and both callers deal with one before they call this.
            return registration.SelectDestination is null
                ? throw new UnreachableException()
                : registration.SelectDestination.Invoke(source, payload);
        }
        finally
        {
            _isDeciding = false;
        }
    }

    private void ThrowIfPayloadTypeDiffers(TTrigger trigger, Type? payloadType, string usage, string remedy)
    {
        _payloadTypes.TryGetValue(trigger, out var declaredType);

        var message = (declaredType, payloadType) switch
        {
            (null, null) => null,
            ({ } declared, { } supplied) when declared == supplied => null,
            (null, { } supplied) =>
                $"Trigger '{trigger}' {usage} with a payload of type '{supplied.Name}', but it has no payload type on this machine. " +
                $"Declare it with SetTriggerPayload<{supplied.Name}>({trigger}).",
            ({ } declared, null) =>
                $"Trigger '{trigger}' {usage} without a payload, but its payload type on this machine is '{declared.Name}'. " +
                $"{remedy} with the descriptor SetTriggerPayload<{declared.Name}>({trigger}) returned.",
            ({ } declared, { } supplied) =>
                $"Trigger '{trigger}' {usage} with a payload of type '{supplied.Name}', " +
                $"but its payload type on this machine is '{declared.Name}'. " +
                $"{remedy} with the descriptor SetTriggerPayload<{declared.Name}>({trigger}) returned.",
        };

        if (message is not null)
        {
            throw new ArgumentException(message, nameof(trigger));
        }
    }
}
