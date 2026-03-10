using System;
using System.Collections.Generic;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.Rendering;

namespace FSM
{
    

public class StateMachine<TKey> where TKey : struct,IConvertible,IComparable
{
    //当前状态
    public IState<TKey> currentState {get;protected set;}

    //上一个状态
    public IState<TKey> lastState {get;protected set;} 

    //当前状态明
    public TKey CurrentStateType {get;protected set;}

    public TKey LastStateType {get;protected set;}

    protected Dictionary<TKey,IState<TKey>> _stateMap;

    public StateMachine()
    {
        _stateMap = new Dictionary<TKey, IState<TKey>>();        
    } 

    //添加新状态
    public void AddState<W>(TKey stateType,W State) where W : IState<TKey>
    {
        if(!_stateMap.TryGetValue(stateType,out _))
        {
            State.stateType = stateType;
            _stateMap.Add(stateType,State);
        }
    }

    //移除状态
    public void RemoveState(TKey stateType)
    {
        if(_stateMap.TryGetValue(stateType,out _))
        {
            _stateMap.Remove(stateType);
        }        
    }

    //初始化状态
    public void OnInit(TKey stateType,object data = null)
    {
        foreach(var pair in _stateMap)
        {
            pair.Value.Machine = this;
            pair.Value.OnInit();
        }        

            currentState = GetState(stateType);
            lastState = currentState;
            currentState?.OnEnter(data);
    }

    //切换状态
    public void ChangeState(TKey stateType,object data = null)
    {
        if(!_stateMap.TryGetValue(stateType,out IState<TKey> state))
        {
            return;
        }      

        lastState = currentState;  
        LastStateType = CurrentStateType;
        
        lastState?.OnLeave(); // 使用 ?. 避免首次切入状态时 lastState 为空报错
        
        currentState = state; // 必须要把新状态赋值给 currentState！否则状态永远不变
        CurrentStateType = currentState.stateType;
        currentState.OnEnter(data);
    }

    public virtual void Update()
    {
        currentState?.OnUpdate();
    }

    public IState<TKey> GetState(TKey stateType)
    {
        if(!_stateMap.TryGetValue(stateType,out IState<TKey> state))
        {
            Debug.LogError($"State:{stateType} does not exist");
            return default;        
        }        
        return state;
    }
    

    public virtual void Release()
        {
            _stateMap?.Clear();
            _stateMap = null;
            currentState = null;
            lastState = null;
        }
}

}
