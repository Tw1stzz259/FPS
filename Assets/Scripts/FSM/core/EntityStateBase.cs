using System;
using FSM;
using UnityEngine;

namespace FSM{
public class EntityStateBase<TKey,TOwner> : IState<TKey> where TKey : struct,IConvertible,IComparable
{
    public EntityStateBase(TOwner owner)
    {
        Owner = owner;
    }

    public TOwner Owner {get;protected set;}
    public TKey stateType {get;set;}
    public StateMachine<TKey> Machine {get;set;}

    //实现IState的虚方法，子类可以选择重写
    public virtual void OnEnter(object data)
    {
    }

    public virtual void OnInit()
    {
    }

    public virtual void OnLeave()
    {
    }

    public virtual void OnUpdate()
    {
    }
}
}
