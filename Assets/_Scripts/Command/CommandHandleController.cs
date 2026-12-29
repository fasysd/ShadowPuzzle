using System.Collections.Generic;
using TMPro;
using UnityEngine;

public abstract class Command
{
    public abstract bool TryExecute();
    public abstract bool TryUndo();
}

public class CommandHandleController : MonoBehaviour
{
    private Stack<Command> _history = new();
    private Stack<Command> _recalls = new();
    [SerializeField] private ObjectEventChannelSO _onAnyCommandExecuted;
    [SerializeField] private ObjectEventChannelSO _onAnyCommandUndone;
    [SerializeField] private ObjectEventChannelSO _onAnyCommandRecalled;

    public void Execute(Command command)
    {
        if (command == null)
            return;

        if (command.TryExecute())
        {
            _onAnyCommandExecuted.RaiseEvent(command);
            _history.Push(command);

            if (_recalls.Count > 0)
                _recalls.Clear();
        }
    }

    public void Undo()
    {
        if (_history.Count == 0)
        {
            Debug.LogWarning("Không còn gì để quay lại!!!");
            return;
        }
        var command = _history.Peek();
        if(command.TryUndo())
        {
            _onAnyCommandUndone.RaiseEvent(command);
            _history.Pop();
            _recalls.Push(command);
        }
    }

    public void Recall()
    {
        if (_recalls.Count == 0)
        {
            Debug.LogWarning("Không còn gì để Recall!");
            return;
        }

        Command command = _recalls.Peek();
        if(command.TryExecute())
        {
            _onAnyCommandRecalled.RaiseEvent(command);
            _recalls.Pop();
            _history.Push(command);
        }
    }
}
