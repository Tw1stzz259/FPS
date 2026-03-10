using System;
using UnityEngine;


namespace FSM
{
    
public interface IState<TKey> where TKey : struct,IConvertible,IComparable
{
   //状态标识
   TKey stateType {get;set;}

   StateMachine<TKey> Machine {get;set;}    //所属哪个状态机


    void OnInit();      //初始化时调用一次

    void OnEnter(object data);     //进入时调用一次

    void OnUpdate();        //每帧调用一次

    void OnLeave();          //离开状态时调用一次

}

}