namespace BioLab;

/// <summary>Двозв'язний список, написаний вручну (без List&lt;T&gt;).</summary>
internal class VirusList : IEnumerable<Virus>
{
    public const int MaxSize = 30;

    private sealed class Node
    {
        public Node(Virus value) => Value = value;
        public Virus Value { get; }
        public Node? Prev { get; set; }
        public Node? Next { get; set; }
    }

    private Node? _head, _tail;
    public int Count { get; private set; }

    /// <summary>Перевантаження квадратних дужок: list[0] - перший елемент.</summary>
    public Virus this[int index] => GetNode(index).Value;

    private Node GetNode(int index)
    {
        if (index < 0 || index >= Count)
            throw new ArgumentException($"Індекс {index} поза межами списку (елементів: {Count}).");

        Node node;
        if (index < Count / 2)
        {
            node = _head!;
            for (int i = 0; i < index; i++) node = node.Next!;
        }
        else
        {
            node = _tail!;
            for (int i = Count - 1; i > index; i--) node = node.Prev!;
        }
        return node;
    }

    public void Add(Virus virus)
    {
        if (Count >= MaxSize)
            throw new InvalidOperationException($"У списку не може бути більше {MaxSize} вірусів.");

        var node = new Node(virus) { Prev = _tail };
        if (_tail != null) _tail.Next = node; else _head = node;
        _tail = node;
        Count++;
    }

    public void RemoveAt(int index)
    {
        Node node = GetNode(index);
        if (node.Prev != null) node.Prev.Next = node.Next; else _head = node.Next;
        if (node.Next != null) node.Next.Prev = node.Prev; else _tail = node.Prev;
        Count--;
        Virus.Release();
    }

    public void Clear()
    {
        while (Count > 0) RemoveAt(0);
    }

    /// <returns>позиція вірусу з таким Id або -1</returns>
    public int IndexOf(int id)
    {
        int i = 0;
        for (var n = _head; n != null; n = n.Next, i++)
            if (n.Value.Id == id) return i;
        return -1;
    }

    public IEnumerable<Virus> Forward()
    {
        for (var n = _head; n != null; n = n.Next) yield return n.Value;
    }

    public IEnumerable<Virus> Backward()
    {
        for (var n = _tail; n != null; n = n.Prev) yield return n.Value;
    }

    public IEnumerable<Virus> SortedBySurvivors() =>
        Forward().OrderByDescending(v => v.Survivors);

    public IEnumerable<Virus> Filter(Func<Virus, bool> predicate) =>
        Forward().Where(predicate);

    public IEnumerator<Virus> GetEnumerator() => Forward().GetEnumerator();
    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
}