using System.Collections.Generic;

// Observer pattern
public interface IHeartObserver { void OnPartSelected(string id); }

// Subject: knows only the interface, not who is listening
public class HeartSelection
{
    readonly List<IHeartObserver> observers = new List<IHeartObserver>();
    public void Subscribe(IHeartObserver o) => observers.Add(o);
    public void Unsubscribe(IHeartObserver o) => observers.Remove(o);
    public void Select(string id) { foreach (var o in observers) o.OnPartSelected(id); }
}
