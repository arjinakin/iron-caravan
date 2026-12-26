using System;
using System.Collections.Generic;
using IronCaravan.Collections;

namespace IronCaravan.Simulation
{
    /// <summary>İki durak arasındaki çift yönlü hat.</summary>
    public readonly struct RouteLine
    {
        public readonly int From, To, Cost;
        public readonly float Minutes;

        public RouteLine(int from, int to, float minutes, int cost)
        {
            From = from;
            To = to;
            Minutes = minutes;
            Cost = cost;
        }
    }

    /// <summary>Hesaplanmış rota.</summary>
    public sealed class Route
    {
        public readonly int[] Stops;
        public readonly float Minutes;
        public readonly int Cost;

        public Route(int[] stops, float minutes, int cost)
        {
            Stops = stops;
            Minutes = minutes;
            Cost = cost;
        }

        /// <summary>Aynı duraklardan aynı sırayla mı geçiyor?</summary>
        public bool SameStops(Route other)
        {
            if (other == null || other.Stops.Length != Stops.Length) return false;
            for (int i = 0; i < Stops.Length; i++)
                if (Stops[i] != other.Stops[i]) return false;
            return true;
        }

        public bool Uses(int a, int b)
        {
            for (int i = 1; i < Stops.Length; i++)
                if ((Stops[i - 1] == a && Stops[i] == b) || (Stops[i - 1] == b && Stops[i] == a)) return true;
            return false;
        }
    }

    /// <summary>
    /// Durak ağı üzerinde rota hesapları. V durak, E hat sayısıdır.
    /// BFS O(V+E), Dijkstra O((V+E) log V). Çalışma dizileri bir kez ayrılır.
    /// </summary>
    public sealed class RoutePlanner
    {
        readonly RouteLine[] lines;
        readonly int stopCount;
        // Durağın komşu hatları: lineIds[firstLine[s] .. firstLine[s+1])
        readonly int[] firstLine, lineIds;

        readonly int[] cameBy; // durağa hangi hatla gelindi; -1 ulaşılmadı, -2 başlangıç
        readonly double[] minutes;
        readonly int[] handles;
        readonly bool[] closed;
        readonly RingQueue<int> frontier;
        readonly MinHeap<int> open;

        public RoutePlanner(int stopCount, RouteLine[] lines)
        {
            this.stopCount = stopCount;
            this.lines = (RouteLine[])lines.Clone(); // SetMinutes çağıranın dizisini bozmasın
            firstLine = new int[stopCount + 1];
            foreach (RouteLine line in lines)
            {
                if (line.Minutes < 0f) throw new ArgumentException("Süre negatif olamaz.", nameof(lines));
                firstLine[line.From + 1]++;
                firstLine[line.To + 1]++;
            }
            for (int i = 0; i < stopCount; i++) firstLine[i + 1] += firstLine[i];
            lineIds = new int[lines.Length * 2];
            var next = (int[])firstLine.Clone();
            for (int i = 0; i < lines.Length; i++)
            {
                lineIds[next[lines[i].From]++] = i;
                lineIds[next[lines[i].To]++] = i;
            }

            cameBy = new int[stopCount];
            minutes = new double[stopCount];
            handles = new int[stopCount];
            closed = new bool[stopCount];
            frontier = new RingQueue<int>(Math.Max(1, stopCount));
            open = new MinHeap<int>(Math.Max(1, stopCount));
        }

        /// <summary>Hattın süresini değiştirir (fırtına gibi). Sonraki hesaplar yeni süreyi kullanır. O(1).</summary>
        public void SetMinutes(int line, float value)
        {
            if (!(value >= 0f)) throw new ArgumentOutOfRangeException(nameof(value));
            RouteLine old = lines[line];
            lines[line] = new RouteLine(old.From, old.To, value, old.Cost);
        }

        /// <summary>Başlangıçtan ulaşılabilen durakları işaretler. BFS.</summary>
        public bool[] FindReachable(int from)
        {
            Search(from);
            var reachable = new bool[stopCount];
            for (int i = 0; i < stopCount; i++) reachable[i] = cameBy[i] != -1;
            return reachable;
        }

        /// <summary>En az duraklı rota; yol yoksa null. BFS.</summary>
        public Route FindFewestStops(int from, int to)
        {
            Search(from);
            return Build(to);
        }

        /// <summary>En kısa süreli rota; yol yoksa null. Dijkstra.</summary>
        public Route FindFastest(int from, int to) => ComputeFastest(from, to) ? Build(to) : null;

        /// <summary>Bellek ayırmadan en kısa süreyi hesaplar.</summary>
        public bool ComputeFastest(int from, int to)
        {
            for (int i = 0; i < stopCount; i++)
            {
                cameBy[i] = -1;
                closed[i] = false;
            }
            open.Clear();
            cameBy[from] = -2;
            minutes[from] = 0;
            handles[from] = open.Push(from, 0);

            while (open.Count > 0)
            {
                int stop = open.Pop();
                if (stop == to) return true;
                closed[stop] = true;
                for (int i = firstLine[stop]; i < firstLine[stop + 1]; i++)
                {
                    int lineId = lineIds[i];
                    int neighbor = Other(lineId, stop);
                    if (closed[neighbor]) continue;
                    double total = minutes[stop] + lines[lineId].Minutes;
                    if (cameBy[neighbor] == -1) handles[neighbor] = open.Push(neighbor, total);
                    else if (total < minutes[neighbor]) open.DecreasePriority(handles[neighbor], total);
                    else continue;
                    minutes[neighbor] = total;
                    cameBy[neighbor] = lineId;
                }
            }
            return false;
        }

        /// <summary>
        /// Masrafı en düşük (yani en kârlı) k rotayı, en kârlıdan başlayarak döndürür.
        /// k elemanlık heap tuttuğu için n rotanın tamamını sıralamaz: O(n log k).
        /// Aynı durağa iki kez uğramayan bütün yolları gezer; küçük haritalar içindir.
        /// </summary>
        public Route[] FindMostProfitable(int from, int to, int k)
        {
            if (k < 1) throw new ArgumentOutOfRangeException(nameof(k));
            var best = new MinHeap<Route>(k + 1);
            var path = new List<int> { from };
            var visited = new bool[stopCount];
            visited[from] = true;
            Explore(from, to, 0f, 0, path, visited, best, k);

            var result = new Route[best.Count];
            for (int i = result.Length - 1; i >= 0; i--) result[i] = best.Pop();
            return result;
        }

        void Explore(int stop, int to, float time, int cost, List<int> path, bool[] visited, MinHeap<Route> best, int k)
        {
            if (stop == to)
            {
                best.Push(new Route(path.ToArray(), time, cost), -cost);
                if (best.Count > k) best.Pop(); // en az kârlı olan elenir
                return;
            }
            for (int i = firstLine[stop]; i < firstLine[stop + 1]; i++)
            {
                RouteLine line = lines[lineIds[i]];
                int neighbor = Other(lineIds[i], stop);
                if (visited[neighbor]) continue;
                visited[neighbor] = true;
                path.Add(neighbor);
                Explore(neighbor, to, time + line.Minutes, cost + line.Cost, path, visited, best, k);
                path.RemoveAt(path.Count - 1);
                visited[neighbor] = false;
            }
        }

        void Search(int from)
        {
            for (int i = 0; i < stopCount; i++) cameBy[i] = -1;
            cameBy[from] = -2;
            frontier.Enqueue(from);
            while (frontier.Count > 0)
            {
                int stop = frontier.Dequeue();
                for (int i = firstLine[stop]; i < firstLine[stop + 1]; i++)
                {
                    int neighbor = Other(lineIds[i], stop);
                    if (cameBy[neighbor] != -1) continue;
                    cameBy[neighbor] = lineIds[i];
                    frontier.Enqueue(neighbor);
                }
            }
        }

        Route Build(int to)
        {
            if (cameBy[to] == -1) return null;
            int count = 1;
            for (int stop = to; cameBy[stop] >= 0; stop = Other(cameBy[stop], stop)) count++;

            var stops = new int[count];
            float time = 0f;
            int cost = 0;
            int current = to;
            for (int i = count - 1; i > 0; i--)
            {
                stops[i] = current;
                RouteLine line = lines[cameBy[current]];
                time += line.Minutes;
                cost += line.Cost;
                current = Other(cameBy[current], current);
            }
            stops[0] = current;
            return new Route(stops, time, cost);
        }

        int Other(int lineId, int stop) => lines[lineId].From == stop ? lines[lineId].To : lines[lineId].From;
    }
}
