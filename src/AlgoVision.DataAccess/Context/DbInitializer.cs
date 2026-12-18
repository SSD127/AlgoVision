using AlgoVision.Core.Entities;
using AlgoVision.Core.Enums;
using Microsoft.EntityFrameworkCore;
using AlgoVision.Core.Security;

namespace AlgoVision.DataAccess.Context;

public static class DbInitializer
{
    public static async Task InitializeAsync(AlgoVisionDbContext context)
    {
        await context.Database.EnsureCreatedAsync();

        if (await context.AlgorithmCategories.AnyAsync())
        {
            // Upgrade the password from the original demo seed (which accidentally stored SHA-256("123")).
            var oldDemoHash = "a665a45920422f9d417e4867efdc4fb8a04a1f3fff1fa07e998e86f7f7a27ae3";
            var demo = await context.Users.FirstOrDefaultAsync(u => u.Username == "admin" && u.PasswordHash == oldDemoHash);
            if (demo != null)
            {
                demo.PasswordHash = PasswordHasher.Hash("Admin123!");
                await context.SaveChangesAsync();
            }
            return; // DB has already been seeded
        }

        // 1. Categories
        var sortingCategory = new AlgorithmCategory("Sıralama Algoritmaları", "Veri dizisini belirli bir düzene göre sıralayan algoritmalar.");
        var searchingCategory = new AlgorithmCategory("Arama Algoritmaları", "Veri koleksiyonunda belirli bir hedef öğeyi bulan algoritmalar.");
        var treeCategory = new AlgorithmCategory("Ağaç Algoritmaları", "Hiyerarşik veri yapıları üzerinde ekleme, silme ve dolaşma algoritmaları.");
        var graphCategory = new AlgorithmCategory("Graf Algoritmaları", "Düğümler ve kenarlardan oluşan çizge yapıları üzerinde yol bulma ve ağaç oluşturma algoritmaları.");

        context.AlgorithmCategories.AddRange(sortingCategory, searchingCategory, treeCategory, graphCategory);
        await context.SaveChangesAsync();

        // 2. Algorithms
        var algorithms = new List<Algorithm>
        {
            // Sorting
            new Algorithm(
                sortingCategory.Id,
                "Bubble Sort (Kabarcık Sıralaması)",
                "Komşu elemanları sırayla karşılaştırıp yanlış sıradalarsa yer değiştiren basit karşılaştırma tabanlı algoritma.",
                @"for i = 0 to n-1:
    for j = 0 to n-i-2:
        if arr[j] > arr[j+1]:
            swap(arr[j], arr[j+1])",
                "Ω(n)", "Θ(n²)", "O(n²)", "O(1)", AlgorithmType.BubbleSort),

            new Algorithm(
                sortingCategory.Id,
                "Selection Sort (Seçmeli Sıralama)",
                "Dizinin sıralanmamış bölümündeki en küçük elemanı bulup sıralı bölümün sonuna ekleyen algoritma.",
                @"for i = 0 to n-1:
    min_idx = i
    for j = i+1 to n:
        if arr[j] < arr[min_idx]:
            min_idx = j
    swap(arr[i], arr[min_idx])",
                "Ω(n²)", "Θ(n²)", "O(n²)", "O(1)", AlgorithmType.SelectionSort),

            new Algorithm(
                sortingCategory.Id,
                "Insertion Sort (Eklemeli Sıralama)",
                "Her adımda sıradaki elemanı sıralı alt dizideki doğru yerine kaydırarak yerleştiren algoritma.",
                @"for i = 1 to n-1:
    key = arr[i]
    j = i - 1
    while j >= 0 and arr[j] > key:
        arr[j+1] = arr[j]
        j = j - 1
    arr[j+1] = key",
                "Ω(n)", "Θ(n²)", "O(n²)", "O(1)", AlgorithmType.InsertionSort),

            new Algorithm(
                sortingCategory.Id,
                "Merge Sort (Birleştirmeli Sıralama)",
                "Böl ve yönet mantığıyla diziyi ikiye bölen, alt dizileri sıralayıp birleştiren stabil algoritma.",
                @"MergeSort(arr, left, right):
    if left < right:
        mid = (left + right) / 2
        MergeSort(arr, left, mid)
        MergeSort(arr, mid+1, right)
        Merge(arr, left, mid, right)",
                "Ω(n log n)", "Θ(n log n)", "O(n log n)", "O(n)", AlgorithmType.MergeSort),

            new Algorithm(
                sortingCategory.Id,
                "Quick Sort (Hızlı Sıralama)",
                "Pivot eleman seçip diziyi pivottan küçük ve büyük olarak bölerek özyinelemeli sıralayan algoritma.",
                @"QuickSort(arr, low, high):
    if low < high:
        pi = Partition(arr, low, high)
        QuickSort(arr, low, pi - 1)
        QuickSort(arr, pi + 1, high)",
                "Ω(n log n)", "Θ(n log n)", "O(n²)", "O(log n)", AlgorithmType.QuickSort),

            new Algorithm(
                sortingCategory.Id,
                "Heap Sort (Yığın Sıralaması)",
                "İkili yığın (max-heap) veri yapısını kullanarak en büyük elemanı tepeye alıp sırayla dizinin sonuna taşıyan algoritma.",
                @"HeapSort(arr):
    BuildMaxHeap(arr)
    for i = n-1 down to 1:
        swap(arr[0], arr[i])
        Heapify(arr, i, 0)",
                "Ω(n log n)", "Θ(n log n)", "O(n log n)", "O(1)", AlgorithmType.HeapSort),

            // Searching
            new Algorithm(
                searchingCategory.Id,
                "Linear Search (Doğrusal Arama)",
                "Dizideki her bir elemanı sırayla kontrol ederek hedef değeri arayan algoritma.",
                @"for i = 0 to n-1:
    if arr[i] == target:
        return i
return -1",
                "Ω(1)", "Θ(n)", "O(n)", "O(1)", AlgorithmType.LinearSearch),

            new Algorithm(
                searchingCategory.Id,
                "Binary Search (İkili Arama)",
                "Sıralı bir dizide arama aralığını her adımda yarıya indirerek logaritmik sürede hedefi bulan algoritma.",
                @"low = 0, high = n - 1
while low <= high:
    mid = (low + high) / 2
    if arr[mid] == target: return mid
    else if arr[mid] < target: low = mid + 1
    else: high = mid - 1
return -1",
                "Ω(1)", "Θ(log n)", "O(log n)", "O(1)", AlgorithmType.BinarySearch),

            // Trees
            new Algorithm(
                treeCategory.Id,
                "Binary Search Tree (İkili Arama Ağacı)",
                "Sol alt ağaçta küçük, sağ alt ağaçta büyük değerlerin yer aldığı hiyerarşik ağaç yapısı ve dolaşma algoritmaları.",
                @"Insert(root, val):
    if root is null: return Node(val)
    if val < root.val: root.left = Insert(root.left, val)
    else: root.right = Insert(root.right, val)
    return root",
                "Ω(log n)", "Θ(log n)", "O(n)", "O(h)", AlgorithmType.BinarySearchTree),

            // Graphs
            new Algorithm(
                graphCategory.Id,
                "Breadth-First Search (BFS)",
                "Kuyruk (Queue) yapısı kullanarak başlangıç düğümünden itibaren katman katman dolaşan graf arama algoritması.",
                @"BFS(start):
    queue.enqueue(start); visited.add(start)
    while queue is not empty:
        v = queue.dequeue()
        for u in neighbors(v):
            if u not in visited:
                visited.add(u); queue.enqueue(u)",
                "Ω(V + E)", "Θ(V + E)", "O(V + E)", "O(V)", AlgorithmType.BreadthFirstSearch),

            new Algorithm(
                graphCategory.Id,
                "Dijkstra En Kısa Yol Algoritması",
                "Ağırlıklı ve negatif ağırlık içermeyen bir grafta tek kaynaktan tüm düğümlere en kısa yolları bulan açgözlü (greedy) algoritma.",
                @"Dijkstra(graph, start):
    dist[start] = 0; pq.push((0, start))
    while pq not empty:
        (d, u) = pq.pop()
        for each neighbor v of u:
            if dist[u] + weight(u,v) < dist[v]:
                dist[v] = dist[u] + weight(u,v)
                pq.push((dist[v], v))",
                "Ω((V + E) log V)", "Θ((V + E) log V)", "O((V + E) log V)", "O(V)", AlgorithmType.Dijkstra),

            new Algorithm(
                graphCategory.Id,
                "Depth-First Search (DFS)",
                "Yığın (Stack) veya özyineleme kullanarak başlangıç düğümünden mümkün olduğunca derine inerek grafı dolaşan algoritma. Geri izleme (backtracking) ile tüm düğümleri ziyaret eder.",
                @"DFS(start):
    stack.push(start); visited.add(start)
    while stack is not empty:
        v = stack.pop()
        for u in neighbors(v):
            if u not in visited:
                visited.add(u)
                stack.push(u)",
                "Ω(V + E)", "Θ(V + E)", "O(V + E)", "O(V)", AlgorithmType.DepthFirstSearch),

            new Algorithm(
                graphCategory.Id,
                "Bellman-Ford En Kısa Yol Algoritması",
                "Negatif ağırlıklı kenarlara sahip yönlü graflarda tek kaynaktan en kısa yolları bulan dinamik programlama tabanlı algoritma. Negatif döngüleri de tespit edebilir.",
                @"BellmanFord(graph, source):
    dist[source] = 0; dist[others] = ∞
    repeat (V - 1) times:
        for each edge (u, v, w):
            if dist[u] + w < dist[v]:
                dist[v] = dist[u] + w
    for each edge (u, v, w):
        if dist[u] + w < dist[v]:
            report 'Negatif döngü var'",
                "Ω(E)", "Θ(V·E)", "O(V·E)", "O(V)", AlgorithmType.BellmanFord),

            new Algorithm(
                graphCategory.Id,
                "Floyd-Warshall En Kısa Yol Algoritması",
                "Tüm düğüm çiftleri arasındaki en kısa yolları bulan dinamik programlama tabanlı algoritma. Negatif kenarlara izin verir ancak negatif döngülerle başa çıkamaz.",
                @"FloydWarshall(graph):
    dist[i][j] = weight(i,j) if edge exists, else ∞
    dist[i][i] = 0
    for k = 0 to V-1:
        for i = 0 to V-1:
            for j = 0 to V-1:
                if dist[i][k] + dist[k][j] < dist[i][j]:
                    dist[i][j] = dist[i][k] + dist[k][j]",
                "Ω(V³)", "Θ(V³)", "O(V³)", "O(V²)", AlgorithmType.FloydWarshall),

            new Algorithm(
                graphCategory.Id,
                "Prim Minimum Yayılan Ağaç Algoritması",
                "Yönsüz ve ağırlıklı bir grafta minimum yayılan ağacı (MST) bulan açgözlü algoritma. Her adımda mevcut ağaca en düşük ağırlıklı kenarla bağlanan düğümü ekler.",
                @"Prim(graph, start):
    inMST = {start}; key[start] = 0
    while inMST.size < V:
        pick edge (u, v) with min weight
            where u in inMST, v not in inMST
        inMST.add(v)
        MST.addEdge(u, v)",
                "Ω(E log V)", "Θ(E log V)", "O(E log V)", "O(V)", AlgorithmType.Prim),

            new Algorithm(
                graphCategory.Id,
                "Kruskal Minimum Yayılan Ağaç Algoritması",
                "Yönsüz ağırlıklı grafta minimum yayılan ağacı (MST) bulan açgözlü algoritma. Tüm kenarları ağırlığa göre sıralar ve döngü oluşturmayan kenarları Union-Find yapısıyla MST'ye ekler.",
                @"Kruskal(graph):
    sort all edges by weight
    initialize Union-Find for each vertex
    for each edge (u, v, w) in sorted order:
        if Find(u) != Find(v):
            MST.addEdge(u, v, w)
            Union(u, v)",
                "Ω(E log E)", "Θ(E log E)", "O(E log E)", "O(V)", AlgorithmType.Kruskal)
        };

        context.Algorithms.AddRange(algorithms);

        // 3. Demo User
        // SHA256 of "Admin123!" for demo credentials
        var demoUser = new User("admin", "admin@algovision.local", PasswordHasher.Hash("Admin123!"), "Sistem Yöneticisi");
        context.Users.Add(demoUser);

        await context.SaveChangesAsync();

        // 4. Sample Dataset
        var sampleDataset = new SavedDataset(
            demoUser.Id,
            "Örnek Karışık Dizi (15 Eleman)",
            "[45, 12, 89, 34, 70, 23, 6, 91, 55, 18, 62, 39, 81, 29, 99]",
            "IntegerArray",
            15);
        context.SavedDatasets.Add(sampleDataset);

        await context.SaveChangesAsync();
    }
}
