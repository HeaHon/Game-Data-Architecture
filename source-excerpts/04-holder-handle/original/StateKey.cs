using System;

/// <summary>
/// 상태 항목의 키. 인스턴스 자체가 식별자(참조 비교)이므로 같은 상태 타입도 키 인스턴스가 다르면 별도 항목이다.
/// 타입 인자가 등록 가능한 데이터 타입을 고정하므로 StateKey에 다른 상태를 넣는 코드는 컴파일되지 않는다.
/// </summary>
public sealed class StateKey<TState> where TState : class, IDisposable
{
    public string Name { get; }

    public StateKey(string name)
    {
        Name = name ?? throw new ArgumentNullException(nameof(name));
    }

    public override string ToString() => $"{Name}<{typeof(TState).Name}>";
}

public static class GameStateKeys
{
    // StaticRoot
    public static readonly StateKey<SoundState> Sound = new("SoundState");

    // Persistent
    public static readonly StateKey<InvenState> Inventory = new("InvenState");
    public static readonly StateKey<PlayerState> Player = new("PlayerState");
    public static readonly StateKey<StageState> Stage = new("StageState");
    public static readonly StateKey<WishState> Wish = new("WishState");
    public static readonly StateKey<FlagState> Flag = new("FlagState");
    public static readonly StateKey<RuntimeState> Runtime = new("RuntimeState");

    // 전투 스코프
    public static readonly StateKey<CombatContextState> CombatContext = new("CombatContext");
    public static readonly StateKey<CombatResourceState> CombatResource = new("CombatResource");
    public static readonly StateKey<LocalCardState> LocalCard = new("LocalCard");
    public static readonly StateKey<TurnHistoryState> TurnHistory = new("TurnHistory");
}
