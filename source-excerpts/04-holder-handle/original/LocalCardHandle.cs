using System.Collections.Generic;

/// <summary>
/// LocalCardState 핸들. 활성 카드 집합, 드로우 덱, 레이아웃별 목록과 각 카드의 Key·OrderInLayout을 함께 맞춘다.
/// 카드 오브젝트는 씬의 도메인 객체라 참조로 내주지만, 목록은 호출자 리스트에 복사한다.
/// </summary>
public readonly struct LocalCardHandle
{
    private readonly StateHolder<LocalCardState> holder;

    internal LocalCardHandle(StateHolder<LocalCardState> holder) => this.holder = holder;

    public bool IsValid => holder.TryRead(out _);

    #region Active cards & live deck

    public bool TryAddActiveCard(CardObject card)
    {
        if (!holder.TryRead(out var state) || card == null) return false;
        state.allActiveCards.Add(card);
        return true;
    }

    public bool TryRemoveActiveCard(CardObject card)
    {
        if (!holder.TryRead(out var state) || card == null) return false;
        state.allActiveCards.Remove(card);
        return true;
    }

    public bool CopyActiveCards(List<CardObject> results)
    {
        if (!holder.TryRead(out var state) || results == null) return false;
        results.Clear();
        results.AddRange(state.allActiveCards);
        return true;
    }

    public bool TryPushToLiveDeck(CardObject card)
    {
        if (!holder.TryRead(out var state) || card == null) return false;
        state.liveDeck.Push(card);
        return true;
    }

    /// <summary>덱이 비었으면 false.</summary>
    public bool TryPopFromLiveDeck(out CardObject card)
    {
        card = holder.TryRead(out var state) && state.liveDeck.Count > 0 ? state.liveDeck.Pop() : null;
        return card != null;
    }

    public bool TryGetLiveDeckCount(out int count)
    {
        count = holder.TryRead(out var state) ? state.liveDeck.Count : 0;
        return state != null;
    }

    /// <summary>뽑힐 순서대로(맨 앞이 다음에 뽑힐 카드) 복사한다.</summary>
    public bool CopyLiveDeck(List<CardObject> results)
    {
        if (!holder.TryRead(out var state) || results == null) return false;
        results.Clear();
        results.AddRange(state.liveDeck);
        return true;
    }

    /// <summary>레이아웃·드로우 덱·활성 카드 목록을 모두 비운다(카드 오브젝트 자체는 건드리지 않는다).</summary>
    public bool TryClearAllCards()
    {
        if (!holder.TryRead(out var state)) return false;
        foreach (var list in state.layouts.Values) list.Clear();
        state.layouts.Clear();
        state.liveDeck.Clear();
        state.allActiveCards.Clear();
        return true;
    }

    #endregion

    #region Layout

    /// <summary>FIELD 레이아웃은 저장된 목록을 OrderInLayout 순으로 정렬한 뒤 복사한다.</summary>
    public bool CopyCardsByLayout(string layoutKey, List<CardObject> results)
    {
        if (!holder.TryRead(out var state) || layoutKey == null || results == null) return false;
        results.Clear();
        results.AddRange(SortedLayout(state, layoutKey));
        return true;
    }

    public bool TryGetCardCountByLayout(string layoutKey, out int count)
    {
        count = 0;
        if (!holder.TryRead(out var state) || layoutKey == null) return false;
        if (state.layouts.TryGetValue(layoutKey, out var list)) count = list.Count;
        return true;
    }

    /// <summary>
    /// 기존 레이아웃에서 빼서 대상 레이아웃에 넣는다. insertIndex가 범위를 벗어나면 맨 뒤에 붙는다.
    /// 대상 레이아웃 전체의 Key·OrderInLayout을 다시 매기고, originLayout이 있으면 옮긴 카드에 기록한다.
    /// </summary>
    public bool TryMoveCardToLayout(string targetLayoutKey, CardObject card, CardLayoutBase originLayout = null, int insertIndex = -1)
    {
        if (!holder.TryRead(out var state) || targetLayoutKey == null || card == null) return false;

        DetachFromCurrentLayout(state, card);

        var target = GetOrCreateLayout(state, targetLayoutKey);
        if (insertIndex < 0 || insertIndex >= target.Count)
            target.Add(card);
        else
            target.Insert(insertIndex, card);

        for (int i = 0; i < target.Count; i++)
        {
            target[i].Key = targetLayoutKey;
            target[i].OrderInLayout = i;
        }

        if (originLayout != null)
            card.OriginLayout = originLayout;
        return true;
    }

    /// <summary>
    /// 고정 슬롯 레이아웃(필드)에 놓는다. 그 슬롯에 있던 다른 카드는 대상 레이아웃에서만 빠지고 displaced로 돌려준다
    /// (그 카드의 Key·OrderInLayout은 바뀌지 않으므로 호출자가 다른 곳으로 옮겨야 한다).
    /// </summary>
    public bool TryPlaceCardToFixedSlot(string targetLayoutKey, CardObject card, CardLayoutBase originLayout, int slotIndex, out CardObject displaced)
    {
        displaced = null;
        if (!holder.TryRead(out var state) || targetLayoutKey == null || card == null || slotIndex < 0) return false;

        var target = GetOrCreateLayout(state, targetLayoutKey);
        displaced = FindAtSlot(state, targetLayoutKey, slotIndex);

        DetachFromCurrentLayout(state, card);
        if (displaced != null && displaced != card)
            target.Remove(displaced);

        target.Remove(card);
        target.Add(card);

        card.Key = targetLayoutKey;
        card.OrderInLayout = slotIndex;
        card.OriginLayout = originLayout;
        return true;
    }

    /// <summary>레이아웃을 비우고, 빠진 카드의 Key·순서·부모 트랜스폼을 초기화한다.</summary>
    public bool TryClearCardsByLayout(string layoutKey)
    {
        if (!holder.TryRead(out var state) || layoutKey == null) return false;
        if (!state.layouts.TryGetValue(layoutKey, out var list)) return true;

        foreach (var card in list)
        {
            card.Key = null;
            card.OrderInLayout = 0;
            card.transform.SetParent(null);
        }
        list.Clear();
        return true;
    }

    public bool TryGetCardAtSlot(string layoutKey, int slotIndex, out CardObject card)
    {
        card = holder.TryRead(out var state) && layoutKey != null ? FindAtSlot(state, layoutKey, slotIndex) : null;
        return card != null;
    }

    public bool TryGetLeftCard(CardObject card, out CardObject left)
    {
        left = holder.TryRead(out var state) ? FindNeighbor(state, card, -1) : null;
        return left != null;
    }

    public bool TryGetRightCard(CardObject card, out CardObject right)
    {
        right = holder.TryRead(out var state) ? FindNeighbor(state, card, 1) : null;
        return right != null;
    }

    #endregion

    private static List<CardObject> GetOrCreateLayout(LocalCardState state, string layoutKey)
    {
        if (!state.layouts.TryGetValue(layoutKey, out var list))
        {
            list = new List<CardObject>();
            state.layouts[layoutKey] = list;
        }
        return list;
    }

    // 필드 목록은 조회 시점에 슬롯 순으로 정렬해 둔다. 저장 순서 자체를 바꾸는 것이 기존 동작이다.
    private static List<CardObject> SortedLayout(LocalCardState state, string layoutKey)
    {
        var list = GetOrCreateLayout(state, layoutKey);
        if (layoutKey == CardLayoutKey.FIELD)
            list.Sort((a, b) => a.OrderInLayout.CompareTo(b.OrderInLayout));
        return list;
    }

    private static CardObject FindAtSlot(LocalCardState state, string layoutKey, int slotIndex)
    {
        foreach (var card in SortedLayout(state, layoutKey))
        {
            if (card.OrderInLayout == slotIndex) return card;
        }
        return null;
    }

    private static CardObject FindNeighbor(LocalCardState state, CardObject card, int offset)
    {
        if (card == null || string.IsNullOrEmpty(card.Key)) return null;
        return FindAtSlot(state, card.Key, card.OrderInLayout + offset);
    }

    private static void DetachFromCurrentLayout(LocalCardState state, CardObject card)
    {
        if (!string.IsNullOrEmpty(card.Key) && state.layouts.TryGetValue(card.Key, out var current))
            current.Remove(card);
    }
}

public static partial class GameStateScopeExtensions
{
    public static bool TryGetLocalCardHandle(this DataScope scope, out LocalCardHandle handle, StateKey<LocalCardState> key = null)
    {
        bool found = TryFindHolder(scope, key ?? GameStateKeys.LocalCard, out var holder);
        handle = new LocalCardHandle(holder);
        return found;
    }
}
