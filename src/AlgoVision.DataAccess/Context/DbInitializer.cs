using AlgoVision.Core.Entities;
using AlgoVision.Core.Enums;
using AlgoVision.Core.Security;
using Microsoft.EntityFrameworkCore;

namespace AlgoVision.DataAccess.Context;

public static class DbInitializer
{
    public static async Task InitializeAsync(AlgoVisionDbContext context)
    {
        await context.Database.EnsureCreatedAsync();

        if (!await context.Users.AnyAsync())
        {
            context.Users.Add(new User(
                "admin",
                "admin@algovision.local",
                PasswordHasher.Hash("Admin123!"),
                "Demo Geliştirici"));
            await context.SaveChangesAsync();
        }

        if (!await context.AlgorithmCategories.AnyAsync())
        {
            context.AlgorithmCategories.AddRange(
                new AlgorithmCategory("Sıralama (Sorting)", "Dizileri belirli bir düzende sıralayan temel ve ileri algoritmalar."),
                new AlgorithmCategory("Arama (Searching)", "Diziler içinde hedef değer bulan doğrusal ve ikili arama algoritmaları."),
                new AlgorithmCategory("Ağaçlar (Trees)", "İkili Arama Ağacı (BST) ve ağaç dolaşma (Inorder, Preorder, Postorder) algoritmaları."),
                new AlgorithmCategory("Graflar (Graphs)", "Graf dolaşma, en kısa yol ve minimum yayılan ağaç (MST) algoritmaları."));
            await context.SaveChangesAsync();
        }

        var categories = await context.AlgorithmCategories.ToListAsync();
        int catSort = categories.First(c => c.Name.Contains("Sıralama")).Id;
        int catSearch = categories.First(c => c.Name.Contains("Arama")).Id;
        int catTree = categories.First(c => c.Name.Contains("Ağaç")).Id;
        int catGraph = categories.First(c => c.Name.Contains("Graf")).Id;

        var existingTypes = (await context.Algorithms.Select(a => a.Type).ToListAsync()).ToHashSet();

        var seedAlgos = new List<Algorithm>
        {
            new(catSort, "Bubble Sort", "Komşu elemanları karşılaştırıp yer değiştirerek en büyük elemanı sona taşır.", "for i=0..n-2: for j=0..n-i-2: if A[j]>A[j+1] swap", "Ω(n)", "Θ(n²)", "O(n²)", "O(1)", AlgorithmType.BubbleSort),
            new(catSort, "Selection Sort", "Sıralanmamış kısımdaki en küçük elemanı bulup başa alır.", "for i=0..n-2: min=argMin(A[i..n-1]); swap(A[i], A[min])", "Ω(n²)", "Θ(n²)", "O(n²)", "O(1)", AlgorithmType.SelectionSort),
            new(catSort, "Insertion Sort", "Her elemanı solundaki sıralı alt diziye doğru konuma ekler.", "for i=1..n-1: shift > A[i] right; place key", "Ω(n)", "Θ(n²)", "O(n²)", "O(1)", AlgorithmType.InsertionSort),
            new(catSort, "Merge Sort", "Böl ve yönet yaklaşımıyla diziyi bölüp sıralı şekilde birleştirir.", "MergeSort(l,r): MergeSort(l,m); MergeSort(m+1,r); Merge", "Ω(n log n)", "Θ(n log n)", "O(n log n)", "O(n)", AlgorithmType.MergeSort),
            new(catSort, "Quick Sort", "Pivot etrafında diziyi bölerek hızlı sıralama yapar.", "QuickSort(l,h): p=Partition(l,h); QuickSort(l,p-1); QuickSort(p+1,h)", "Ω(n log n)", "Θ(n log n)", "O(n²)", "O(log n)", AlgorithmType.QuickSort),
            new(catSort, "Heap Sort", "Max-Heap kullanarak en büyük elemanı çıkarıp sıralar.", "BuildMaxHeap(A); for i=n-1..1: swap(A[0],A[i]); Heapify(i,0)", "Ω(n log n)", "Θ(n log n)", "O(n log n)", "O(1)", AlgorithmType.HeapSort),

            new(catSearch, "Linear Search", "Diziyi baştan sona sırayla tarayarak hedefi arar.", "for i=0..n-1: if A[i]==target return i; return -1", "Ω(1)", "Θ(n)", "O(n)", "O(1)", AlgorithmType.LinearSearch),
            new(catSearch, "Binary Search", "Sıralı dizide arama aralığını her adımda yarıya böler.", "while l<=h: mid=(l+h)/2; check A[mid] vs target", "Ω(1)", "Θ(log n)", "O(log n)", "O(1)", AlgorithmType.BinarySearch),

            new(catTree, "Binary Search Tree (BST)", "Düğümleri sol < kök < sağ kuralıyla ikili arama ağacına yerleştirir.", "Insert(node,val): if val<node.val go left else right", "Ω(log n)", "Θ(log n)", "O(n)", "O(h)", AlgorithmType.BinarySearchTree),
            new(catTree, "BST Inorder Traversal", "Ağacı Sol → Kök → Sağ sırasıyla dolaşır.", "Inorder(n): Inorder(n.left); visit(n); Inorder(n.right)", "Ω(n)", "Θ(n)", "O(n)", "O(h)", AlgorithmType.BstInorderTraversal),
            new(catTree, "BST Preorder Traversal", "Ağacı Kök → Sol → Sağ sırasıyla dolaşır.", "Preorder(n): visit(n); Preorder(n.left); Preorder(n.right)", "Ω(n)", "Θ(n)", "O(n)", "O(h)", AlgorithmType.BstPreorderTraversal),
            new(catTree, "BST Postorder Traversal", "Ağacı Sol → Sağ → Kök sırasıyla dolaşır.", "Postorder(n): Postorder(n.left); Postorder(n.right); visit(n)", "Ω(n)", "Θ(n)", "O(n)", "O(h)", AlgorithmType.BstPostorderTraversal),
            new(catTree, "BST Search", "Hedef değeri kökten başlayıp küçükse sola, büyükse sağa inerek arar.", "node=root; while node: if t==node.val return node; node = t<node.val ? left : right", "Ω(1)", "Θ(log n)", "O(n)", "O(1)", AlgorithmType.BstSearch),
            new(catTree, "BST Delete", "Hedef düğümü yaprak, tek çocuklu ve iki çocuklu durumlara göre siler.", "node=Search(t); if two children: node.val=min(right).val, node=successor; replace node with its child", "Ω(1)", "Θ(log n)", "O(n)", "O(1)", AlgorithmType.BstDelete),

            new(catGraph, "BFS (Breadth-First Search)", "Kuyruk kullanarak grafı katman katman dolaşır.", "Q.enqueue(s); while Q: u=Q.dequeue(); visit neighbors", "Ω(V+E)", "Θ(V+E)", "O(V+E)", "O(V)", AlgorithmType.BreadthFirstSearch),
            new(catGraph, "DFS (Depth-First Search)", "Grafı derinlemesine özyinelemeli/yığın ile dolaşır.", "DFS(u): visited.add(u); for v in adj[u]: if !visited DFS(v)", "Ω(V+E)", "Θ(V+E)", "O(V+E)", "O(V)", AlgorithmType.DepthFirstSearch),
            new(catGraph, "Dijkstra", "Negatif ağırlıksız graflarda en kısa yolları hesaplar.", "PQ.push(s,0); while PQ: relax outgoing edges", "Ω((V+E) log V)", "Θ((V+E) log V)", "O((V+E) log V)", "O(V)", AlgorithmType.Dijkstra),
            new(catGraph, "Bellman-Ford", "Negatif ağırlıkları destekleyen ve negatif çevrim tespit eden en kısa yol algoritması.", "repeat V-1 times: relax all edges; check negative cycle", "Ω(E)", "Θ(V·E)", "O(V·E)", "O(V)", AlgorithmType.BellmanFord),
            new(catGraph, "Floyd-Warshall", "Tüm düğüm çiftleri arasında dinamik programlama ile en kısa yol matrisi üretir.", "for k,i,j: d[i][j]=min(d[i][j], d[i][k]+d[k][j])", "Ω(V³)", "Θ(V³)", "O(V³)", "O(V²)", AlgorithmType.FloydWarshall),
            new(catGraph, "Prim (MST)", "Başlangıç düğümünden en ucuz komşu kenarı seçerek MST kurar.", "while |MST|<V: pick min crossing edge (u,v)", "Ω(E log V)", "Θ(E log V)", "O(E log V)", "O(V+E)", AlgorithmType.Prim),
            new(catGraph, "Kruskal (MST)", "Kenarları sıralayıp Disjoint Set ile çevrimsiz MST oluşturur.", "sort edges; for (u,v): if Find(u)!=Find(v) Union(u,v)", "Ω(E log E)", "Θ(E log E)", "O(E log E)", "O(V+E)", AlgorithmType.Kruskal)
        };

        var missing = seedAlgos.Where(a => !existingTypes.Contains(a.Type)).ToList();
        if (missing.Count > 0)
        {
            context.Algorithms.AddRange(missing);
            await context.SaveChangesAsync();
        }
    }
}
