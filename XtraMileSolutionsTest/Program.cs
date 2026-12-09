using System;
using System.Collections.Generic;

public class Program
{
	public static void Main()
	{
		string[] warriors = { "swordsmen", "archers", "mages", "healers" }; // priority order
		const int maxPerClass = 2;
		const int maxMember = 5;

		// How many of each class are still waiting
		var remaining = new Dictionary<string, int>();
		foreach (var w in warriors)
		{
			Console.WriteLine($"Enter {w}:");
			remaining[w] = Convert.ToInt32(Console.ReadLine());
		}

		int total = remaining["swordsmen"] + remaining["archers"] + remaining["mages"] + remaining["healers"];
		int totalDragons = (int)Math.Ceiling((double)total / maxMember);

		for (int i = 1; i <= totalDragons; i++)
		{
			var team = new Dictionary<string, int>();
			int seats = 0;

			// Step 1: take one of each class
			foreach (var w in warriors)
			{
				team[w] = 0;
				if (remaining[w] > 0)
				{
					team[w]++;
					remaining[w]--;
					seats++;
				}
			}

			// Step 2: fill empty seats in priority order, max 2 per class
			foreach (var w in warriors)
			{
				while (seats < maxMember && team[w] < maxPerClass && remaining[w] > 0)
				{
					team[w]++;
					remaining[w]--;
					seats++;
				}
			}

			// Step 3: still empty seats? take anyone left, so nobody is left behind
			foreach (var w in warriors)
			{
				while (seats < maxMember && remaining[w] > 0)
				{
					team[w]++;
					remaining[w]--;
					seats++;
				}
			}

			Console.WriteLine($"Dragon {i}: {team["swordsmen"]} swordsmen, {team["archers"]} archers, {team["mages"]} mages, {team["healers"]} healers");
		}
	}
}