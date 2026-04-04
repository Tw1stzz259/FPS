using System;
using UnityEngine;
using UnityEngine.Events;

namespace FSM{
public class StateEntity<TState> : MonoBehaviour where TState : struct, IConvertible, IComparable
{
    private StateMachine<TState> _stateMachine;

    protected bool enableStateMachineUpdate = true;
    public StateMachine<TState> StateMachine => _stateMachine;

    public UnityEvent<TState> OnStateChanged;

    protected virtual void InitEntity()
    {
        OnStateChanged = new UnityEvent<TState>();
        InitState();
    }

    protected virtual void InitState()
    {
        _stateMachine = new StateMachine<TState>();        
    }

    
    protected void Update()
    {
        if (enableStateMachineUpdate)
        {
            _stateMachine?.Update();
        }
    }

    public virtual void ChangeState(TState stateType,bool force = false)
    {
        ChangeState(stateType,null,force);
    }

    public virtual void ChangeState(TState stateType,object data,bool force = false)
    {
        if(_stateMachine == null) return;

        if(!Equals(stateType,_stateMachine.CurrentStateType) || force)
            {
                _stateMachine.ChangeState(stateType,data);

                OnStateChanged?.Invoke(stateType);
            }        
    }
}
}
