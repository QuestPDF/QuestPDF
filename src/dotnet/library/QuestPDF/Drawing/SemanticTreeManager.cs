using System;
using System.Collections.Generic;
using QuestPDF.Infrastructure;

namespace QuestPDF.Drawing;

internal class SemanticTreeNode
{
    public int NodeId { get; set; }
    public string Type { get; set; } = "";
    public string? Alt { get; set; }
    public string? Lang { get; set; }

    // created lazily: the majority of nodes are leaves with neither children nor attributes
    public List<SemanticTreeNode>? Children { get; private set; }
    public List<Attribute>? Attributes { get; private set; }

    public void AddChild(SemanticTreeNode child)
    {
        Children ??= [];
        Children.Add(child);
    }

    public void AddAttribute(Attribute attribute)
    {
        Attributes ??= [];
        Attributes.Add(attribute);
    }

    public class Attribute
    {
        public string Owner { get; set; }
        public string Name { get; set; }
        public object Value { get; set; }
    }
}

class SemanticTreeManager
{
    private int CurrentNodeId { get; set; }
    private SemanticTreeNode? Root { get; set; }
    private Stack<SemanticTreeNode> Stack { get; set; } = [];

    public SemanticTreeManager()
    {
        PopulateWithTopLevelNode();
    }

    private void PopulateWithTopLevelNode()
    {
        AddNode(new SemanticTreeNode
        {
            NodeId = GetNextNodeId(),
            Type = "Document"
        });
    }
    
    public int GetNextNodeId()
    {
        CurrentNodeId++;
        return CurrentNodeId;
    }
    
    public void AddNode(SemanticTreeNode node)
    {
        if (Root == null)
        {
            Root = node;
            Stack.Push(node);
            return;
        }
        
        Stack.Peek()?.AddChild(node);
    }
    
    public void PushOnStack(SemanticTreeNode node)
    {
        Stack.Push(node);
    }
    
    public void PopStack()
    {
        Stack.Pop();
    }
    
    public SemanticTreeNode? TryPeekStack()
    {
        return Stack.Count > 0 ? Stack.Peek() : null;
    }
    
    /// <summary>
    /// Returns the innermost node of the given type that the current content is nested in, or null.
    /// </summary>
    public SemanticTreeNode? TryFindAncestorOfType(string type)
    {
        // Stack<T> enumerates from the top with a struct enumerator: no allocation
        foreach (var node in Stack)
        {
            if (node.Type == type)
                return node;
        }

        return null;
    }
    
    public void Reset()
    {
        CurrentNodeId = 0;
        Root = null;
        Stack.Clear();

        // the next rendering pass must start from the same state as the first one:
        // without the top-level node, the first node registered later (e.g. by Lazy content)
        // becomes the root and stays on the stack, where it is found as an ancestor of unrelated content
        PopulateWithTopLevelNode();
    }

    public SemanticTreeNode? GetSemanticTree()
    {
        return Root;
    }
    
    #region Artifacts
    
    private int ArtifactNestingLevel { get; set; } = 0;
    
    public void BeginArtifactContent()
    {
        ArtifactNestingLevel++;
    }
    
    public void EndArtifactContent()
    {
        ArtifactNestingLevel--;
    }
    
    public bool IsCurrentContentArtifact()
    {
        return ArtifactNestingLevel > 0;
    }
    
    #endregion
    
    #region State

    public class StateSnapshot
    {
        internal int CurrentNodeId { get; init; }
    }
    
    public StateSnapshot GetState()
    {
        return new StateSnapshot
        {
            CurrentNodeId = CurrentNodeId
        };
    }
    
    public void SetState(StateSnapshot state)
    {
        CurrentNodeId = state.CurrentNodeId;
    }
    
    #endregion
}

class SemanticTreeSnapshots(SemanticTreeManager? semanticTreeManager, IPageContext pageContext)
{
    private IList<SemanticTreeManager.StateSnapshot> Snapshots { get; } = [];

    public SemanticTreeSnapshotScope? StartSemanticStateScope(int index)
    {
        if (semanticTreeManager == null)
            return null;
        
        var originalSemanticState = semanticTreeManager.GetState();
        
        if (index >= Snapshots.Count)
        {
            Snapshots.Add(originalSemanticState);
        }
        else
        {
            var snapshot = Snapshots[index];
            semanticTreeManager.SetState(snapshot);
        }
        
        return new SemanticTreeSnapshotScope(() =>
        {
            if (pageContext.IsInitialRenderingPhase)
                return;
                
            semanticTreeManager.SetState(originalSemanticState);
        });
    }

    public class SemanticTreeSnapshotScope(Action resetState) : IDisposable
    {
        public void Dispose()
        {
            resetState();
            GC.SuppressFinalize(this);
        }
    }
}

internal readonly ref struct SemanticScope : IDisposable
{
    private IDrawingCanvas DrawingCanvas { get; }
    private int OriginalSemanticNodeId { get; }

    public SemanticScope(IDrawingCanvas drawingCanvas, int nodeId)
    {
        DrawingCanvas = drawingCanvas;
        OriginalSemanticNodeId = drawingCanvas.GetSemanticNodeId();
        DrawingCanvas.SetSemanticNodeId(nodeId);
    }
    
    public void Dispose()
    {
        DrawingCanvas.SetSemanticNodeId(OriginalSemanticNodeId);
    }
}

internal static class SemanticCanvasExtensions
{
    public static SemanticScope StartSemanticScopeWithNodeId(this IDrawingCanvas canvas, int nodeId)
    {
        return new SemanticScope(canvas, nodeId);
    }
}