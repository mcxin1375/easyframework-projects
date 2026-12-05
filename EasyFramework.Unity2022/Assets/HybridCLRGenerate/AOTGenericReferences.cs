using System.Collections.Generic;
public class AOTGenericReferences : UnityEngine.MonoBehaviour
{

    // {{ AOT assemblies
    public static readonly IReadOnlyList<string> PatchedAOTAssemblyList = new List<string>
    {
        "EasyFramework.dll",
        "mscorlib.dll",
    };
    // }}

    // {{ constraint implement type
    // }} 

    // {{ AOT generic types
    // EasyFramework.Controller<object>
    // EasyFramework.ETask.Awaiter<object>
    // EasyFramework.ETask.ETaskStateMachine<object>
    // EasyFramework.ETask.TaskAwaiter<object>
    // EasyFramework.ETask<object>
    // EasyFramework.ETaskMethodBuilder<object>
    // EasyFramework.IETaskAwaiter<object>
    // EasyFramework.UIGridItemBehaviour<int>
    // EasyFramework.UIScrollRectList<object,int>
    // System.Action<int>
    // System.Action<object,int>
    // System.Action<object>
    // System.Collections.Generic.ArraySortHelper<int>
    // System.Collections.Generic.Comparer<int>
    // System.Collections.Generic.Dictionary.Enumerator<int,object>
    // System.Collections.Generic.Dictionary.KeyCollection.Enumerator<int,object>
    // System.Collections.Generic.Dictionary.KeyCollection<int,object>
    // System.Collections.Generic.Dictionary.ValueCollection.Enumerator<int,object>
    // System.Collections.Generic.Dictionary.ValueCollection<int,object>
    // System.Collections.Generic.Dictionary<int,object>
    // System.Collections.Generic.EqualityComparer<int>
    // System.Collections.Generic.EqualityComparer<object>
    // System.Collections.Generic.ICollection<System.Collections.Generic.KeyValuePair<int,object>>
    // System.Collections.Generic.ICollection<int>
    // System.Collections.Generic.IComparer<int>
    // System.Collections.Generic.IEnumerable<System.Collections.Generic.KeyValuePair<int,object>>
    // System.Collections.Generic.IEnumerable<System.Collections.Generic.KeyValuePair<object,object>>
    // System.Collections.Generic.IEnumerable<int>
    // System.Collections.Generic.IEnumerator<System.Collections.Generic.KeyValuePair<int,object>>
    // System.Collections.Generic.IEnumerator<int>
    // System.Collections.Generic.IEqualityComparer<int>
    // System.Collections.Generic.IList<int>
    // System.Collections.Generic.KeyValuePair<int,object>
    // System.Collections.Generic.KeyValuePair<object,object>
    // System.Collections.Generic.List.Enumerator<int>
    // System.Collections.Generic.List<int>
    // System.Collections.Generic.ObjectComparer<int>
    // System.Collections.Generic.ObjectEqualityComparer<int>
    // System.Collections.Generic.ObjectEqualityComparer<object>
    // System.Collections.Generic.Queue.Enumerator<int>
    // System.Collections.Generic.Queue.Enumerator<object>
    // System.Collections.Generic.Queue<int>
    // System.Collections.Generic.Queue<object>
    // System.Collections.ObjectModel.ReadOnlyCollection<int>
    // System.Comparison<int>
    // System.Func<object>
    // System.Predicate<int>
    // }}

    public void RefMethods()
    {
        // System.Void EasyFramework.ETaskMethodBuilder.AwaitUnsafeOnCompleted<EasyFramework.ETask.Awaiter<object>,Game.Runtime.HotUpdate.<Enter>d__0>(EasyFramework.ETask.Awaiter<object>&,Game.Runtime.HotUpdate.<Enter>d__0&)
        // System.Void EasyFramework.ETaskMethodBuilder.AwaitUnsafeOnCompleted<EasyFramework.ETask.Awaiter<object>,Game.Runtime.MainController.<OnEnterAsync>d__0>(EasyFramework.ETask.Awaiter<object>&,Game.Runtime.MainController.<OnEnterAsync>d__0&)
        // System.Void EasyFramework.ETaskMethodBuilder.Start<Game.Runtime.HotUpdate.<Enter>d__0>(Game.Runtime.HotUpdate.<Enter>d__0&)
        // System.Void EasyFramework.ETaskMethodBuilder.Start<Game.Runtime.MainController.<OnEnterAsync>d__0>(Game.Runtime.MainController.<OnEnterAsync>d__0&)
    }
}
