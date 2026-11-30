namespace MYG.Electrical.Core.Editing;

/// <summary>Komut tabanlı Geri Al / İleri Al yığını.</summary>
public sealed class UndoRedoManager
{
    public const int DefaultCapacity = 500;

    private readonly LinkedList<IEditCommand> _undo = new();
    private readonly Stack<IEditCommand> _redo = new();
    private readonly int _capacity;
    private List<IEditCommand>? _group;
    private int _groupDepth;

    public UndoRedoManager(int capacity = DefaultCapacity) => _capacity = capacity;

    public bool CanUndo => _undo.Count > 0;
    public bool CanRedo => _redo.Count > 0;
    public string? UndoDescription => _undo.Last?.Value.Description;

    /// <summary>Sıradaki geri alınacak komut (çalıştırmadan).</summary>
    public IEditCommand? PeekUndo => _undo.Last?.Value;

    /// <summary>Sıradaki ileri alınacak komut (çalıştırmadan).</summary>
    public IEditCommand? PeekRedo => _redo.Count > 0 ? _redo.Peek() : null;
    public string? RedoDescription => _redo.Count > 0 ? _redo.Peek().Description : null;

    /// <summary>Yığın değiştiğinde tetiklenir (UI komut durumları için).</summary>
    public event EventHandler? Changed;

    public void Execute(IEditCommand command)
    {
        command.Execute();
        Push(command);
    }

    /// <summary>Zaten uygulanmış bir değişikliği (ör. sürükleme sonrası taşıma) yığına ekler.</summary>
    public void Push(IEditCommand command)
    {
        if (_group is not null)
        {
            _group.Add(command);
            return;
        }
        _undo.AddLast(command);
        if (_undo.Count > _capacity)
        {
            _undo.RemoveFirst();
        }
        _redo.Clear();
        Changed?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>Açık bir grup varken eklenen komutlar biriktirilir; <see cref="EndGroup"/> hepsini tek adım yapar.</summary>
    public bool IsGrouping => _group is not null;

    /// <summary>
    /// Komut gruplamayı başlatır (çoklu seçimde ortak özelliği hepsine uygulamak gibi). İç içe çağrılar tek grupta toplanır.
    /// </summary>
    public void BeginGroup()
    {
        _groupDepth++;
        _group ??= [];
    }

    /// <summary>Grubu kapatır; birden çok komut varsa <paramref name="wrap"/> ile tek komut olarak yığına ekler.</summary>
    public void EndGroup(Func<IReadOnlyList<IEditCommand>, IEditCommand> wrap)
    {
        if (_groupDepth == 0 || --_groupDepth > 0)
        {
            return;
        }
        var commands = _group!;
        _group = null;
        switch (commands.Count)
        {
            case 0:
                return;
            case 1:
                Push(commands[0]);
                break;
            default:
                Push(wrap(commands));
                break;
        }
    }

    public void Undo()
    {
        if (_undo.Last is not { } node)
        {
            return;
        }
        _undo.RemoveLast();
        node.Value.Undo();
        _redo.Push(node.Value);
        Changed?.Invoke(this, EventArgs.Empty);
    }

    public void Redo()
    {
        if (_redo.Count == 0)
        {
            return;
        }
        var cmd = _redo.Pop();
        cmd.Execute();
        _undo.AddLast(cmd);
        Changed?.Invoke(this, EventArgs.Empty);
    }

    public void Clear()
    {
        _undo.Clear();
        _redo.Clear();
        Changed?.Invoke(this, EventArgs.Empty);
    }
}
