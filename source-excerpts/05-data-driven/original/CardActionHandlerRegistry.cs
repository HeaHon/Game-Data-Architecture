using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UnityEngine;

public class CardActionHandlerRegistry
{
    private readonly Dictionary<string, ICardActionHandler> handlers = new(StringComparer.OrdinalIgnoreCase);

    public CardActionHandlerRegistry()
    {
        RegisterHandlersAutomatically();
    }

    /// <summary>
    /// 현재 어셈블리 내의 모든 IActionHandler 구현체를 찾아 자동으로 인스턴스화하고 등록합니다.
    /// </summary>
    private void RegisterHandlersAutomatically()
    {
        // 1. IActionHandler 인터페이스 타입 추출
        var handlerType = typeof(ICardActionHandler);

        // 2. 리플렉션으로 IActionHandler를 구현하는 '실체 클래스'들만 필터링
        var types = AppDomain.CurrentDomain.GetAssemblies()
            .SelectMany(assembly =>
            {
                try
                {
                    return assembly.GetTypes();
                }
                catch (ReflectionTypeLoadException e)
                {
                    // 예외 발생 시 로드 가능한 타입만 반환
                    return e.Types.Where(t => t != null);
                }
            })
            .Where(t => handlerType.IsAssignableFrom(t)
                     && !t.IsInterface
                     && !t.IsAbstract);

        // 3. 인스턴스 생성 후 딕셔너리에 자동 등록
        foreach (var type in types)
        {
            try
            {
                // 매개변수 없는 기본 생성자로 인스턴스 생성
                if (Activator.CreateInstance(type) is ICardActionHandler handler)
                {
                    if (string.IsNullOrEmpty(handler.ActionType))
                    {
                        Debug.LogWarning($"[ActionHandlerRegistry] {type.Name}의 ActionType이 비어있어 등록을 건너뜁니다.");
                        continue;
                    }

                    if (handlers.ContainsKey(handler.ActionType))
                    {
                        Debug.LogError($"[ActionHandlerRegistry] 중복된 ActionType 발견: '{handler.ActionType}' ({type.Name})");
                        continue;
                    }

                    handlers.Add(handler.ActionType, handler);
                    Debug.Log($"[ActionHandlerRegistry] 액션 핸들러 자동 등록 완료: {handler.ActionType} -> {type.Name}");
                }
            }
            catch (Exception ex)
            {
                Debug.LogError($"[ActionHandlerRegistry] {type.Name} 핸들러 생성 중 오류 발생: {ex.Message}");
            }
        }
    }

    public void Register(ICardActionHandler handler)
    {
        handlers[handler.ActionType] = handler;
    }

    public bool TryGetHandler(string actionType, out ICardActionHandler handler)
    {
        return handlers.TryGetValue(actionType, out handler);
    }
}
