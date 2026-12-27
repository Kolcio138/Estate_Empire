namespace EstateEmpire.Core
{
    /// <summary>
    /// The career building, in the save format of FloorPlanFile: ten apartments round a corridor
    /// with a central hall. Drawn in Free Build. To change it, save a new plan there (F5) and
    /// paste floorplan.txt over the text below. Front doors and furniture are added by Career.
    /// </summary>
    internal static class CareerFloor
    {
        public const string Plan = @"EstateEmpire 4
size 35 35
h 2 10 None
h 2 13 None
h 2 16 None
h 2 18 None
h 2 21 None
h 2 24 None
h 3 10 None
h 3 13 None
h 3 16 None
h 3 18 None
h 3 21 None
h 3 24 None
h 4 10 None
h 4 12 None
h 4 16 None
h 4 18 None
h 4 22 None
h 4 24 None
h 5 10 None
h 5 12 Door
h 5 16 Door
h 5 18 Door
h 5 22 Door
h 5 24 None
h 6 10 Window
h 6 12 None
h 6 16 None
h 6 18 None
h 6 22 None
h 6 24 Window
h 7 10 None
h 7 12 None
h 7 16 None
h 7 18 None
h 7 22 None
h 7 24 None
h 8 10 None
h 8 13 None
h 8 16 None
h 8 18 None
h 8 21 None
h 8 24 None
h 9 10 Window
h 9 13 None
h 9 16 None
h 9 18 None
h 9 21 None
h 9 24 Window
h 10 10 Window
h 10 13 Door
h 10 16 Door
h 10 18 Door
h 10 21 Door
h 10 24 Window
h 11 10 None
h 11 13 None
h 11 16 None
h 11 18 None
h 11 21 None
h 11 24 None
h 12 10 None
h 12 13 Door
h 12 21 Door
h 12 24 None
h 13 10 None
h 13 13 None
h 13 21 None
h 13 24 None
h 14 7 None
h 14 10 None
h 14 14 None
h 14 20 None
h 14 24 None
h 14 27 None
h 15 7 None
h 15 10 Door
h 15 14 None
h 15 20 None
h 15 24 Door
h 15 27 None
h 16 7 None
h 16 10 None
h 16 14 None
h 16 20 None
h 16 24 None
h 16 27 None
h 17 7 Window
h 17 10 None
h 17 14 Door
h 17 20 Door
h 17 24 None
h 17 27 Window
h 18 7 Window
h 18 10 Door
h 18 14 None
h 18 20 None
h 18 24 Door
h 18 27 Window
h 19 7 None
h 19 10 None
h 19 14 None
h 19 20 None
h 19 24 None
h 19 27 None
h 20 7 None
h 20 10 None
h 20 14 None
h 20 20 None
h 20 24 None
h 20 27 None
h 21 10 None
h 21 13 None
h 21 21 None
h 21 24 None
h 22 10 None
h 22 13 Door
h 22 21 Door
h 22 24 None
h 23 10 None
h 23 13 None
h 23 16 None
h 23 18 None
h 23 21 None
h 23 24 None
h 24 10 Window
h 24 13 Door
h 24 16 Door
h 24 18 Door
h 24 21 Door
h 24 24 Window
h 25 10 Window
h 25 13 None
h 25 16 None
h 25 18 None
h 25 21 None
h 25 24 Window
h 26 10 None
h 26 13 None
h 26 16 None
h 26 18 None
h 26 21 None
h 26 24 None
h 27 10 None
h 27 12 None
h 27 16 None
h 27 18 None
h 27 22 None
h 27 24 None
h 28 10 Window
h 28 12 None
h 28 16 None
h 28 18 None
h 28 22 None
h 28 24 Window
h 29 10 None
h 29 12 Door
h 29 16 Door
h 29 18 Door
h 29 22 Door
h 29 24 None
h 30 10 None
h 30 12 None
h 30 16 None
h 30 18 None
h 30 22 None
h 30 24 None
h 31 10 None
h 31 13 None
h 31 16 None
h 31 18 None
h 31 21 None
h 31 24 None
h 32 10 None
h 32 13 None
h 32 16 None
h 32 18 None
h 32 21 None
h 32 24 None
v 2 10 None
v 2 11 None
v 2 12 None
v 2 13 Window
v 2 14 None
v 2 15 Window
v 2 16 None
v 2 17 None
v 2 18 Window
v 2 19 None
v 2 20 Window
v 2 21 None
v 2 22 None
v 2 23 None
v 4 10 None
v 4 11 None
v 4 12 Door
v 4 21 Door
v 4 22 None
v 4 23 None
v 8 10 None
v 8 11 None
v 8 12 None
v 8 13 None
v 8 14 None
v 8 15 None
v 8 18 None
v 8 19 None
v 8 20 None
v 8 21 None
v 8 22 None
v 8 23 None
v 12 10 None
v 12 11 None
v 12 12 None
v 12 21 None
v 12 22 None
v 12 23 None
v 14 7 None
v 14 8 None
v 14 9 None
v 14 10 None
v 14 11 None
v 14 12 None
v 14 13 None
v 14 20 None
v 14 21 None
v 14 22 None
v 14 23 None
v 14 24 None
v 14 25 None
v 14 26 None
v 16 7 None
v 16 8 None
v 16 9 None
v 16 24 None
v 16 25 None
v 16 26 None
v 21 7 Window
v 21 8 None
v 21 9 Window
v 21 10 None
v 21 11 None
v 21 12 None
v 21 13 None
v 21 20 None
v 21 21 None
v 21 22 None
v 21 23 None
v 21 24 Window
v 21 25 None
v 21 26 Window
v 23 10 None
v 23 11 None
v 23 12 None
v 23 21 None
v 23 22 None
v 23 23 None
v 27 10 None
v 27 11 None
v 27 12 None
v 27 13 None
v 27 14 None
v 27 15 None
v 27 18 None
v 27 19 None
v 27 20 None
v 27 21 None
v 27 22 None
v 27 23 None
v 31 10 None
v 31 11 None
v 31 12 Door
v 31 21 Door
v 31 22 None
v 31 23 None
v 33 10 None
v 33 11 None
v 33 12 None
v 33 13 Window
v 33 14 None
v 33 15 Window
v 33 16 None
v 33 17 None
v 33 18 Window
v 33 19 None
v 33 20 Window
v 33 21 None
v 33 22 None
v 33 23 None
u 2 10 North 1
u 2 10 East 1
u 2 10 South 1
u 2 10 West 1
u 2 11 North 1
u 2 11 East 1
u 2 11 South 1
u 2 11 West 1
u 2 12 North 1
u 2 12 East 1
u 2 12 South 1
u 2 12 West 1
u 2 13 North 1
u 2 13 East 1
u 2 13 South 1
u 2 13 West 1
u 2 14 North 1
u 2 14 East 1
u 2 14 South 1
u 2 14 West 1
u 2 15 North 1
u 2 15 East 1
u 2 15 South 1
u 2 15 West 1
u 2 18 North 2
u 2 18 East 2
u 2 18 South 2
u 2 18 West 2
u 2 19 North 2
u 2 19 East 2
u 2 19 South 2
u 2 19 West 2
u 2 20 North 2
u 2 20 East 2
u 2 20 South 2
u 2 20 West 2
u 2 21 North 2
u 2 21 East 2
u 2 21 South 2
u 2 21 West 2
u 2 22 North 2
u 2 22 East 2
u 2 22 South 2
u 2 22 West 2
u 2 23 North 2
u 2 23 East 2
u 2 23 South 2
u 2 23 West 2
u 3 10 North 1
u 3 10 East 1
u 3 10 South 1
u 3 10 West 1
u 3 11 North 1
u 3 11 East 1
u 3 11 South 1
u 3 11 West 1
u 3 12 North 1
u 3 12 East 1
u 3 12 South 1
u 3 12 West 1
u 3 13 North 1
u 3 13 East 1
u 3 13 South 1
u 3 13 West 1
u 3 14 North 1
u 3 14 East 1
u 3 14 South 1
u 3 14 West 1
u 3 15 North 1
u 3 15 East 1
u 3 15 South 1
u 3 15 West 1
u 3 18 North 2
u 3 18 East 2
u 3 18 South 2
u 3 18 West 2
u 3 19 North 2
u 3 19 East 2
u 3 19 South 2
u 3 19 West 2
u 3 20 North 2
u 3 20 East 2
u 3 20 South 2
u 3 20 West 2
u 3 21 North 2
u 3 21 East 2
u 3 21 South 2
u 3 21 West 2
u 3 22 North 2
u 3 22 East 2
u 3 22 South 2
u 3 22 West 2
u 3 23 North 2
u 3 23 East 2
u 3 23 South 2
u 3 23 West 2
u 4 10 North 1
u 4 10 East 1
u 4 10 South 1
u 4 10 West 1
u 4 11 North 1
u 4 11 East 1
u 4 11 South 1
u 4 11 West 1
u 4 12 North 1
u 4 12 East 1
u 4 12 South 1
u 4 12 West 1
u 4 13 North 1
u 4 13 East 1
u 4 13 South 1
u 4 13 West 1
u 4 14 North 1
u 4 14 East 1
u 4 14 South 1
u 4 14 West 1
u 4 15 North 1
u 4 15 East 1
u 4 15 South 1
u 4 15 West 1
u 4 18 North 2
u 4 18 East 2
u 4 18 South 2
u 4 18 West 2
u 4 19 North 2
u 4 19 East 2
u 4 19 South 2
u 4 19 West 2
u 4 20 North 2
u 4 20 East 2
u 4 20 South 2
u 4 20 West 2
u 4 21 North 2
u 4 21 East 2
u 4 21 South 2
u 4 21 West 2
u 4 22 North 2
u 4 22 East 2
u 4 22 South 2
u 4 22 West 2
u 4 23 North 2
u 4 23 East 2
u 4 23 South 2
u 4 23 West 2
u 5 10 North 1
u 5 10 East 1
u 5 10 South 1
u 5 10 West 1
u 5 11 North 1
u 5 11 East 1
u 5 11 South 1
u 5 11 West 1
u 5 12 North 1
u 5 12 East 1
u 5 12 South 1
u 5 12 West 1
u 5 13 North 1
u 5 13 East 1
u 5 13 South 1
u 5 13 West 1
u 5 14 North 1
u 5 14 East 1
u 5 14 South 1
u 5 14 West 1
u 5 15 North 1
u 5 15 East 1
u 5 15 South 1
u 5 15 West 1
u 5 18 North 2
u 5 18 East 2
u 5 18 South 2
u 5 18 West 2
u 5 19 North 2
u 5 19 East 2
u 5 19 South 2
u 5 19 West 2
u 5 20 North 2
u 5 20 East 2
u 5 20 South 2
u 5 20 West 2
u 5 21 North 2
u 5 21 East 2
u 5 21 South 2
u 5 21 West 2
u 5 22 North 2
u 5 22 East 2
u 5 22 South 2
u 5 22 West 2
u 5 23 North 2
u 5 23 East 2
u 5 23 South 2
u 5 23 West 2
u 6 10 North 1
u 6 10 East 1
u 6 10 South 1
u 6 10 West 1
u 6 11 North 1
u 6 11 East 1
u 6 11 South 1
u 6 11 West 1
u 6 12 North 1
u 6 12 East 1
u 6 12 South 1
u 6 12 West 1
u 6 13 North 1
u 6 13 East 1
u 6 13 South 1
u 6 13 West 1
u 6 14 North 1
u 6 14 East 1
u 6 14 South 1
u 6 14 West 1
u 6 15 North 1
u 6 15 East 1
u 6 15 South 1
u 6 15 West 1
u 6 18 North 2
u 6 18 East 2
u 6 18 South 2
u 6 18 West 2
u 6 19 North 2
u 6 19 East 2
u 6 19 South 2
u 6 19 West 2
u 6 20 North 2
u 6 20 East 2
u 6 20 South 2
u 6 20 West 2
u 6 21 North 2
u 6 21 East 2
u 6 21 South 2
u 6 21 West 2
u 6 22 North 2
u 6 22 East 2
u 6 22 South 2
u 6 22 West 2
u 6 23 North 2
u 6 23 East 2
u 6 23 South 2
u 6 23 West 2
u 7 10 North 1
u 7 10 East 1
u 7 10 South 1
u 7 10 West 1
u 7 11 North 1
u 7 11 East 1
u 7 11 South 1
u 7 11 West 1
u 7 12 North 1
u 7 12 East 1
u 7 12 South 1
u 7 12 West 1
u 7 13 North 1
u 7 13 East 1
u 7 13 South 1
u 7 13 West 1
u 7 14 North 1
u 7 14 East 1
u 7 14 South 1
u 7 14 West 1
u 7 15 North 1
u 7 15 East 1
u 7 15 South 1
u 7 15 West 1
u 7 18 North 2
u 7 18 East 2
u 7 18 South 2
u 7 18 West 2
u 7 19 North 2
u 7 19 East 2
u 7 19 South 2
u 7 19 West 2
u 7 20 North 2
u 7 20 East 2
u 7 20 South 2
u 7 20 West 2
u 7 21 North 2
u 7 21 East 2
u 7 21 South 2
u 7 21 West 2
u 7 22 North 2
u 7 22 East 2
u 7 22 South 2
u 7 22 West 2
u 7 23 North 2
u 7 23 East 2
u 7 23 South 2
u 7 23 West 2
u 8 10 North 4
u 8 10 East 4
u 8 10 South 4
u 8 10 West 4
u 8 11 North 4
u 8 11 East 4
u 8 11 South 4
u 8 11 West 4
u 8 12 North 4
u 8 12 East 4
u 8 12 South 4
u 8 12 West 4
u 8 13 North 4
u 8 13 East 4
u 8 13 South 4
u 8 13 West 4
u 8 14 North 4
u 8 14 East 4
u 8 14 South 4
u 8 14 West 4
u 8 15 North 4
u 8 15 East 4
u 8 15 South 4
u 8 15 West 4
u 8 18 North 3
u 8 18 East 3
u 8 18 South 3
u 8 18 West 3
u 8 19 North 3
u 8 19 East 3
u 8 19 South 3
u 8 19 West 3
u 8 20 North 3
u 8 20 East 3
u 8 20 South 3
u 8 20 West 3
u 8 21 North 3
u 8 21 East 3
u 8 21 South 3
u 8 21 West 3
u 8 22 North 3
u 8 22 East 3
u 8 22 South 3
u 8 22 West 3
u 8 23 North 3
u 8 23 East 3
u 8 23 South 3
u 8 23 West 3
u 9 10 North 4
u 9 10 East 4
u 9 10 South 4
u 9 10 West 4
u 9 11 North 4
u 9 11 East 4
u 9 11 South 4
u 9 11 West 4
u 9 12 North 4
u 9 12 East 4
u 9 12 South 4
u 9 12 West 4
u 9 13 North 4
u 9 13 East 4
u 9 13 South 4
u 9 13 West 4
u 9 14 North 4
u 9 14 East 4
u 9 14 South 4
u 9 14 West 4
u 9 15 North 4
u 9 15 East 4
u 9 15 South 4
u 9 15 West 4
u 9 18 North 3
u 9 18 East 3
u 9 18 South 3
u 9 18 West 3
u 9 19 North 3
u 9 19 East 3
u 9 19 South 3
u 9 19 West 3
u 9 20 North 3
u 9 20 East 3
u 9 20 South 3
u 9 20 West 3
u 9 21 North 3
u 9 21 East 3
u 9 21 South 3
u 9 21 West 3
u 9 22 North 3
u 9 22 East 3
u 9 22 South 3
u 9 22 West 3
u 9 23 North 3
u 9 23 East 3
u 9 23 South 3
u 9 23 West 3
u 10 10 North 4
u 10 10 East 4
u 10 10 South 4
u 10 10 West 4
u 10 11 North 4
u 10 11 East 4
u 10 11 South 4
u 10 11 West 4
u 10 12 North 4
u 10 12 East 4
u 10 12 South 4
u 10 12 West 4
u 10 13 North 4
u 10 13 East 4
u 10 13 South 4
u 10 13 West 4
u 10 14 North 4
u 10 14 East 4
u 10 14 South 4
u 10 14 West 4
u 10 15 North 4
u 10 15 East 4
u 10 15 South 4
u 10 15 West 4
u 10 18 North 3
u 10 18 East 3
u 10 18 South 3
u 10 18 West 3
u 10 19 North 3
u 10 19 East 3
u 10 19 South 3
u 10 19 West 3
u 10 20 North 3
u 10 20 East 3
u 10 20 South 3
u 10 20 West 3
u 10 21 North 3
u 10 21 East 3
u 10 21 South 3
u 10 21 West 3
u 10 22 North 3
u 10 22 East 3
u 10 22 South 3
u 10 22 West 3
u 10 23 North 3
u 10 23 East 3
u 10 23 South 3
u 10 23 West 3
u 11 10 North 4
u 11 10 East 4
u 11 10 South 4
u 11 10 West 4
u 11 11 North 4
u 11 11 East 4
u 11 11 South 4
u 11 11 West 4
u 11 12 North 4
u 11 12 East 4
u 11 12 South 4
u 11 12 West 4
u 11 13 North 4
u 11 13 East 4
u 11 13 South 4
u 11 13 West 4
u 11 14 North 4
u 11 14 East 4
u 11 14 South 4
u 11 14 West 4
u 11 15 North 4
u 11 15 East 4
u 11 15 South 4
u 11 15 West 4
u 11 18 North 3
u 11 18 East 3
u 11 18 South 3
u 11 18 West 3
u 11 19 North 3
u 11 19 East 3
u 11 19 South 3
u 11 19 West 3
u 11 20 North 3
u 11 20 East 3
u 11 20 South 3
u 11 20 West 3
u 11 21 North 3
u 11 21 East 3
u 11 21 South 3
u 11 21 West 3
u 11 22 North 3
u 11 22 East 3
u 11 22 South 3
u 11 22 West 3
u 11 23 North 3
u 11 23 East 3
u 11 23 South 3
u 11 23 West 3
u 12 10 North 4
u 12 10 East 4
u 12 10 South 4
u 12 10 West 4
u 12 11 North 4
u 12 11 East 4
u 12 11 South 4
u 12 11 West 4
u 12 12 North 4
u 12 12 East 4
u 12 12 South 4
u 12 12 West 4
u 12 13 North 4
u 12 13 East 4
u 12 13 South 4
u 12 13 West 4
u 12 14 North 4
u 12 14 East 4
u 12 14 South 4
u 12 14 West 4
d 12 15 Backslash None
u 12 15 South 4
u 12 15 West 4
d 12 18 Slash None
u 12 18 North 3
u 12 18 West 3
u 12 19 North 3
u 12 19 East 3
u 12 19 South 3
u 12 19 West 3
u 12 20 North 3
u 12 20 East 3
u 12 20 South 3
u 12 20 West 3
u 12 21 North 3
u 12 21 East 3
u 12 21 South 3
u 12 21 West 3
u 12 22 North 3
u 12 22 East 3
u 12 22 South 3
u 12 22 West 3
u 12 23 North 3
u 12 23 East 3
u 12 23 South 3
u 12 23 West 3
u 13 10 North 4
u 13 10 East 4
u 13 10 South 4
u 13 10 West 4
u 13 11 North 4
u 13 11 East 4
u 13 11 South 4
u 13 11 West 4
u 13 12 North 4
u 13 12 East 4
u 13 12 South 4
u 13 12 West 4
u 13 13 North 4
u 13 13 East 4
u 13 13 South 4
u 13 13 West 4
d 13 14 Backslash None
u 13 14 South 4
u 13 14 West 4
d 13 19 Slash None
u 13 19 North 3
u 13 19 West 3
u 13 20 North 3
u 13 20 East 3
u 13 20 South 3
u 13 20 West 3
u 13 21 North 3
u 13 21 East 3
u 13 21 South 3
u 13 21 West 3
u 13 22 North 3
u 13 22 East 3
u 13 22 South 3
u 13 22 West 3
u 13 23 North 3
u 13 23 East 3
u 13 23 South 3
u 13 23 West 3
u 14 7 North 9
u 14 7 East 9
u 14 7 South 9
u 14 7 West 9
u 14 8 North 9
u 14 8 East 9
u 14 8 South 9
u 14 8 West 9
u 14 9 North 9
u 14 9 East 9
u 14 9 South 9
u 14 9 West 9
u 14 10 North 9
u 14 10 East 9
u 14 10 South 9
u 14 10 West 9
u 14 11 North 9
u 14 11 East 9
u 14 11 South 9
u 14 11 West 9
u 14 12 North 9
u 14 12 East 9
u 14 12 South 9
u 14 12 West 9
u 14 13 North 9
u 14 13 East 9
u 14 13 South 9
u 14 13 West 9
u 14 20 North 10
u 14 20 East 10
u 14 20 South 10
u 14 20 West 10
u 14 21 North 10
u 14 21 East 10
u 14 21 South 10
u 14 21 West 10
u 14 22 North 10
u 14 22 East 10
u 14 22 South 10
u 14 22 West 10
u 14 23 North 10
u 14 23 East 10
u 14 23 South 10
u 14 23 West 10
u 14 24 North 10
u 14 24 East 10
u 14 24 South 10
u 14 24 West 10
u 14 25 North 10
u 14 25 East 10
u 14 25 South 10
u 14 25 West 10
u 14 26 North 10
u 14 26 East 10
u 14 26 South 10
u 14 26 West 10
u 15 7 North 9
u 15 7 East 9
u 15 7 South 9
u 15 7 West 9
u 15 8 North 9
u 15 8 East 9
u 15 8 South 9
u 15 8 West 9
u 15 9 North 9
u 15 9 East 9
u 15 9 South 9
u 15 9 West 9
u 15 10 North 9
u 15 10 East 9
u 15 10 South 9
u 15 10 West 9
u 15 11 North 9
u 15 11 East 9
u 15 11 South 9
u 15 11 West 9
u 15 12 North 9
u 15 12 East 9
u 15 12 South 9
u 15 12 West 9
u 15 13 North 9
u 15 13 East 9
u 15 13 South 9
u 15 13 West 9
u 15 20 North 10
u 15 20 East 10
u 15 20 South 10
u 15 20 West 10
u 15 21 North 10
u 15 21 East 10
u 15 21 South 10
u 15 21 West 10
u 15 22 North 10
u 15 22 East 10
u 15 22 South 10
u 15 22 West 10
u 15 23 North 10
u 15 23 East 10
u 15 23 South 10
u 15 23 West 10
u 15 24 North 10
u 15 24 East 10
u 15 24 South 10
u 15 24 West 10
u 15 25 North 10
u 15 25 East 10
u 15 25 South 10
u 15 25 West 10
u 15 26 North 10
u 15 26 East 10
u 15 26 South 10
u 15 26 West 10
u 16 7 North 9
u 16 7 East 9
u 16 7 South 9
u 16 7 West 9
u 16 8 North 9
u 16 8 East 9
u 16 8 South 9
u 16 8 West 9
u 16 9 North 9
u 16 9 East 9
u 16 9 South 9
u 16 9 West 9
u 16 10 North 9
u 16 10 East 9
u 16 10 South 9
u 16 10 West 9
u 16 11 North 9
u 16 11 East 9
u 16 11 South 9
u 16 11 West 9
u 16 12 North 9
u 16 12 East 9
u 16 12 South 9
u 16 12 West 9
u 16 13 North 9
u 16 13 East 9
u 16 13 South 9
u 16 13 West 9
u 16 20 North 10
u 16 20 East 10
u 16 20 South 10
u 16 20 West 10
u 16 21 North 10
u 16 21 East 10
u 16 21 South 10
u 16 21 West 10
u 16 22 North 10
u 16 22 East 10
u 16 22 South 10
u 16 22 West 10
u 16 23 North 10
u 16 23 East 10
u 16 23 South 10
u 16 23 West 10
u 16 24 North 10
u 16 24 East 10
u 16 24 South 10
u 16 24 West 10
u 16 25 North 10
u 16 25 East 10
u 16 25 South 10
u 16 25 West 10
u 16 26 North 10
u 16 26 East 10
u 16 26 South 10
u 16 26 West 10
u 17 7 North 9
u 17 7 East 9
u 17 7 South 9
u 17 7 West 9
u 17 8 North 9
u 17 8 East 9
u 17 8 South 9
u 17 8 West 9
u 17 9 North 9
u 17 9 East 9
u 17 9 South 9
u 17 9 West 9
u 17 10 North 9
u 17 10 East 9
u 17 10 South 9
u 17 10 West 9
u 17 11 North 9
u 17 11 East 9
u 17 11 South 9
u 17 11 West 9
u 17 12 North 9
u 17 12 East 9
u 17 12 South 9
u 17 12 West 9
u 17 13 North 9
u 17 13 East 9
u 17 13 South 9
u 17 13 West 9
u 17 20 North 10
u 17 20 East 10
u 17 20 South 10
u 17 20 West 10
u 17 21 North 10
u 17 21 East 10
u 17 21 South 10
u 17 21 West 10
u 17 22 North 10
u 17 22 East 10
u 17 22 South 10
u 17 22 West 10
u 17 23 North 10
u 17 23 East 10
u 17 23 South 10
u 17 23 West 10
u 17 24 North 10
u 17 24 East 10
u 17 24 South 10
u 17 24 West 10
u 17 25 North 10
u 17 25 East 10
u 17 25 South 10
u 17 25 West 10
u 17 26 North 10
u 17 26 East 10
u 17 26 South 10
u 17 26 West 10
u 18 7 North 9
u 18 7 East 9
u 18 7 South 9
u 18 7 West 9
u 18 8 North 9
u 18 8 East 9
u 18 8 South 9
u 18 8 West 9
u 18 9 North 9
u 18 9 East 9
u 18 9 South 9
u 18 9 West 9
u 18 10 North 9
u 18 10 East 9
u 18 10 South 9
u 18 10 West 9
u 18 11 North 9
u 18 11 East 9
u 18 11 South 9
u 18 11 West 9
u 18 12 North 9
u 18 12 East 9
u 18 12 South 9
u 18 12 West 9
u 18 13 North 9
u 18 13 East 9
u 18 13 South 9
u 18 13 West 9
u 18 20 North 10
u 18 20 East 10
u 18 20 South 10
u 18 20 West 10
u 18 21 North 10
u 18 21 East 10
u 18 21 South 10
u 18 21 West 10
u 18 22 North 10
u 18 22 East 10
u 18 22 South 10
u 18 22 West 10
u 18 23 North 10
u 18 23 East 10
u 18 23 South 10
u 18 23 West 10
u 18 24 North 10
u 18 24 East 10
u 18 24 South 10
u 18 24 West 10
u 18 25 North 10
u 18 25 East 10
u 18 25 South 10
u 18 25 West 10
u 18 26 North 10
u 18 26 East 10
u 18 26 South 10
u 18 26 West 10
u 19 7 North 9
u 19 7 East 9
u 19 7 South 9
u 19 7 West 9
u 19 8 North 9
u 19 8 East 9
u 19 8 South 9
u 19 8 West 9
u 19 9 North 9
u 19 9 East 9
u 19 9 South 9
u 19 9 West 9
u 19 10 North 9
u 19 10 East 9
u 19 10 South 9
u 19 10 West 9
u 19 11 North 9
u 19 11 East 9
u 19 11 South 9
u 19 11 West 9
u 19 12 North 9
u 19 12 East 9
u 19 12 South 9
u 19 12 West 9
u 19 13 North 9
u 19 13 East 9
u 19 13 South 9
u 19 13 West 9
u 19 20 North 10
u 19 20 East 10
u 19 20 South 10
u 19 20 West 10
u 19 21 North 10
u 19 21 East 10
u 19 21 South 10
u 19 21 West 10
u 19 22 North 10
u 19 22 East 10
u 19 22 South 10
u 19 22 West 10
u 19 23 North 10
u 19 23 East 10
u 19 23 South 10
u 19 23 West 10
u 19 24 North 10
u 19 24 East 10
u 19 24 South 10
u 19 24 West 10
u 19 25 North 10
u 19 25 East 10
u 19 25 South 10
u 19 25 West 10
u 19 26 North 10
u 19 26 East 10
u 19 26 South 10
u 19 26 West 10
u 20 7 North 9
u 20 7 East 9
u 20 7 South 9
u 20 7 West 9
u 20 8 North 9
u 20 8 East 9
u 20 8 South 9
u 20 8 West 9
u 20 9 North 9
u 20 9 East 9
u 20 9 South 9
u 20 9 West 9
u 20 10 North 9
u 20 10 East 9
u 20 10 South 9
u 20 10 West 9
u 20 11 North 9
u 20 11 East 9
u 20 11 South 9
u 20 11 West 9
u 20 12 North 9
u 20 12 East 9
u 20 12 South 9
u 20 12 West 9
u 20 13 North 9
u 20 13 East 9
u 20 13 South 9
u 20 13 West 9
u 20 20 North 10
u 20 20 East 10
u 20 20 South 10
u 20 20 West 10
u 20 21 North 10
u 20 21 East 10
u 20 21 South 10
u 20 21 West 10
u 20 22 North 10
u 20 22 East 10
u 20 22 South 10
u 20 22 West 10
u 20 23 North 10
u 20 23 East 10
u 20 23 South 10
u 20 23 West 10
u 20 24 North 10
u 20 24 East 10
u 20 24 South 10
u 20 24 West 10
u 20 25 North 10
u 20 25 East 10
u 20 25 South 10
u 20 25 West 10
u 20 26 North 10
u 20 26 East 10
u 20 26 South 10
u 20 26 West 10
u 21 10 North 5
u 21 10 East 5
u 21 10 South 5
u 21 10 West 5
u 21 11 North 5
u 21 11 East 5
u 21 11 South 5
u 21 11 West 5
u 21 12 North 5
u 21 12 East 5
u 21 12 South 5
u 21 12 West 5
u 21 13 North 5
u 21 13 East 5
u 21 13 South 5
u 21 13 West 5
d 21 14 Slash None
u 21 14 East 5
u 21 14 South 5
d 21 19 Backslash None
u 21 19 North 8
u 21 19 East 8
u 21 20 North 8
u 21 20 East 8
u 21 20 South 8
u 21 20 West 8
u 21 21 North 8
u 21 21 East 8
u 21 21 South 8
u 21 21 West 8
u 21 22 North 8
u 21 22 East 8
u 21 22 South 8
u 21 22 West 8
u 21 23 North 8
u 21 23 East 8
u 21 23 South 8
u 21 23 West 8
u 22 10 North 5
u 22 10 East 5
u 22 10 South 5
u 22 10 West 5
u 22 11 North 5
u 22 11 East 5
u 22 11 South 5
u 22 11 West 5
u 22 12 North 5
u 22 12 East 5
u 22 12 South 5
u 22 12 West 5
u 22 13 North 5
u 22 13 East 5
u 22 13 South 5
u 22 13 West 5
u 22 14 North 5
u 22 14 East 5
u 22 14 South 5
u 22 14 West 5
d 22 15 Slash None
u 22 15 East 5
u 22 15 South 5
d 22 18 Backslash None
u 22 18 North 8
u 22 18 East 8
u 22 19 North 8
u 22 19 East 8
u 22 19 South 8
u 22 19 West 8
u 22 20 North 8
u 22 20 East 8
u 22 20 South 8
u 22 20 West 8
u 22 21 North 8
u 22 21 East 8
u 22 21 South 8
u 22 21 West 8
u 22 22 North 8
u 22 22 East 8
u 22 22 South 8
u 22 22 West 8
u 22 23 North 8
u 22 23 East 8
u 22 23 South 8
u 22 23 West 8
u 23 10 North 5
u 23 10 East 5
u 23 10 South 5
u 23 10 West 5
u 23 11 North 5
u 23 11 East 5
u 23 11 South 5
u 23 11 West 5
u 23 12 North 5
u 23 12 East 5
u 23 12 South 5
u 23 12 West 5
u 23 13 North 5
u 23 13 East 5
u 23 13 South 5
u 23 13 West 5
u 23 14 North 5
u 23 14 East 5
u 23 14 South 5
u 23 14 West 5
u 23 15 North 5
u 23 15 East 5
u 23 15 South 5
u 23 15 West 5
u 23 18 North 8
u 23 18 East 8
u 23 18 South 8
u 23 18 West 8
u 23 19 North 8
u 23 19 East 8
u 23 19 South 8
u 23 19 West 8
u 23 20 North 8
u 23 20 East 8
u 23 20 South 8
u 23 20 West 8
u 23 21 North 8
u 23 21 East 8
u 23 21 South 8
u 23 21 West 8
u 23 22 North 8
u 23 22 East 8
u 23 22 South 8
u 23 22 West 8
u 23 23 North 8
u 23 23 East 8
u 23 23 South 8
u 23 23 West 8
u 24 10 North 5
u 24 10 East 5
u 24 10 South 5
u 24 10 West 5
u 24 11 North 5
u 24 11 East 5
u 24 11 South 5
u 24 11 West 5
u 24 12 North 5
u 24 12 East 5
u 24 12 South 5
u 24 12 West 5
u 24 13 North 5
u 24 13 East 5
u 24 13 South 5
u 24 13 West 5
u 24 14 North 5
u 24 14 East 5
u 24 14 South 5
u 24 14 West 5
u 24 15 North 5
u 24 15 East 5
u 24 15 South 5
u 24 15 West 5
u 24 18 North 8
u 24 18 East 8
u 24 18 South 8
u 24 18 West 8
u 24 19 North 8
u 24 19 East 8
u 24 19 South 8
u 24 19 West 8
u 24 20 North 8
u 24 20 East 8
u 24 20 South 8
u 24 20 West 8
u 24 21 North 8
u 24 21 East 8
u 24 21 South 8
u 24 21 West 8
u 24 22 North 8
u 24 22 East 8
u 24 22 South 8
u 24 22 West 8
u 24 23 North 8
u 24 23 East 8
u 24 23 South 8
u 24 23 West 8
u 25 10 North 5
u 25 10 East 5
u 25 10 South 5
u 25 10 West 5
u 25 11 North 5
u 25 11 East 5
u 25 11 South 5
u 25 11 West 5
u 25 12 North 5
u 25 12 East 5
u 25 12 South 5
u 25 12 West 5
u 25 13 North 5
u 25 13 East 5
u 25 13 South 5
u 25 13 West 5
u 25 14 North 5
u 25 14 East 5
u 25 14 South 5
u 25 14 West 5
u 25 15 North 5
u 25 15 East 5
u 25 15 South 5
u 25 15 West 5
u 25 18 North 8
u 25 18 East 8
u 25 18 South 8
u 25 18 West 8
u 25 19 North 8
u 25 19 East 8
u 25 19 South 8
u 25 19 West 8
u 25 20 North 8
u 25 20 East 8
u 25 20 South 8
u 25 20 West 8
u 25 21 North 8
u 25 21 East 8
u 25 21 South 8
u 25 21 West 8
u 25 22 North 8
u 25 22 East 8
u 25 22 South 8
u 25 22 West 8
u 25 23 North 8
u 25 23 East 8
u 25 23 South 8
u 25 23 West 8
u 26 10 North 5
u 26 10 East 5
u 26 10 South 5
u 26 10 West 5
u 26 11 North 5
u 26 11 East 5
u 26 11 South 5
u 26 11 West 5
u 26 12 North 5
u 26 12 East 5
u 26 12 South 5
u 26 12 West 5
u 26 13 North 5
u 26 13 East 5
u 26 13 South 5
u 26 13 West 5
u 26 14 North 5
u 26 14 East 5
u 26 14 South 5
u 26 14 West 5
u 26 15 North 5
u 26 15 East 5
u 26 15 South 5
u 26 15 West 5
u 26 18 North 8
u 26 18 East 8
u 26 18 South 8
u 26 18 West 8
u 26 19 North 8
u 26 19 East 8
u 26 19 South 8
u 26 19 West 8
u 26 20 North 8
u 26 20 East 8
u 26 20 South 8
u 26 20 West 8
u 26 21 North 8
u 26 21 East 8
u 26 21 South 8
u 26 21 West 8
u 26 22 North 8
u 26 22 East 8
u 26 22 South 8
u 26 22 West 8
u 26 23 North 8
u 26 23 East 8
u 26 23 South 8
u 26 23 West 8
u 27 10 North 6
u 27 10 East 6
u 27 10 South 6
u 27 10 West 6
u 27 11 North 6
u 27 11 East 6
u 27 11 South 6
u 27 11 West 6
u 27 12 North 6
u 27 12 East 6
u 27 12 South 6
u 27 12 West 6
u 27 13 North 6
u 27 13 East 6
u 27 13 South 6
u 27 13 West 6
u 27 14 North 6
u 27 14 East 6
u 27 14 South 6
u 27 14 West 6
u 27 15 North 6
u 27 15 East 6
u 27 15 South 6
u 27 15 West 6
u 27 18 North 7
u 27 18 East 7
u 27 18 South 7
u 27 18 West 7
u 27 19 North 7
u 27 19 East 7
u 27 19 South 7
u 27 19 West 7
u 27 20 North 7
u 27 20 East 7
u 27 20 South 7
u 27 20 West 7
u 27 21 North 7
u 27 21 East 7
u 27 21 South 7
u 27 21 West 7
u 27 22 North 7
u 27 22 East 7
u 27 22 South 7
u 27 22 West 7
u 27 23 North 7
u 27 23 East 7
u 27 23 South 7
u 27 23 West 7
u 28 10 North 6
u 28 10 East 6
u 28 10 South 6
u 28 10 West 6
u 28 11 North 6
u 28 11 East 6
u 28 11 South 6
u 28 11 West 6
u 28 12 North 6
u 28 12 East 6
u 28 12 South 6
u 28 12 West 6
u 28 13 North 6
u 28 13 East 6
u 28 13 South 6
u 28 13 West 6
u 28 14 North 6
u 28 14 East 6
u 28 14 South 6
u 28 14 West 6
u 28 15 North 6
u 28 15 East 6
u 28 15 South 6
u 28 15 West 6
u 28 18 North 7
u 28 18 East 7
u 28 18 South 7
u 28 18 West 7
u 28 19 North 7
u 28 19 East 7
u 28 19 South 7
u 28 19 West 7
u 28 20 North 7
u 28 20 East 7
u 28 20 South 7
u 28 20 West 7
u 28 21 North 7
u 28 21 East 7
u 28 21 South 7
u 28 21 West 7
u 28 22 North 7
u 28 22 East 7
u 28 22 South 7
u 28 22 West 7
u 28 23 North 7
u 28 23 East 7
u 28 23 South 7
u 28 23 West 7
u 29 10 North 6
u 29 10 East 6
u 29 10 South 6
u 29 10 West 6
u 29 11 North 6
u 29 11 East 6
u 29 11 South 6
u 29 11 West 6
u 29 12 North 6
u 29 12 East 6
u 29 12 South 6
u 29 12 West 6
u 29 13 North 6
u 29 13 East 6
u 29 13 South 6
u 29 13 West 6
u 29 14 North 6
u 29 14 East 6
u 29 14 South 6
u 29 14 West 6
u 29 15 North 6
u 29 15 East 6
u 29 15 South 6
u 29 15 West 6
u 29 18 North 7
u 29 18 East 7
u 29 18 South 7
u 29 18 West 7
u 29 19 North 7
u 29 19 East 7
u 29 19 South 7
u 29 19 West 7
u 29 20 North 7
u 29 20 East 7
u 29 20 South 7
u 29 20 West 7
u 29 21 North 7
u 29 21 East 7
u 29 21 South 7
u 29 21 West 7
u 29 22 North 7
u 29 22 East 7
u 29 22 South 7
u 29 22 West 7
u 29 23 North 7
u 29 23 East 7
u 29 23 South 7
u 29 23 West 7
u 30 10 North 6
u 30 10 East 6
u 30 10 South 6
u 30 10 West 6
u 30 11 North 6
u 30 11 East 6
u 30 11 South 6
u 30 11 West 6
u 30 12 North 6
u 30 12 East 6
u 30 12 South 6
u 30 12 West 6
u 30 13 North 6
u 30 13 East 6
u 30 13 South 6
u 30 13 West 6
u 30 14 North 6
u 30 14 East 6
u 30 14 South 6
u 30 14 West 6
u 30 15 North 6
u 30 15 East 6
u 30 15 South 6
u 30 15 West 6
u 30 18 North 7
u 30 18 East 7
u 30 18 South 7
u 30 18 West 7
u 30 19 North 7
u 30 19 East 7
u 30 19 South 7
u 30 19 West 7
u 30 20 North 7
u 30 20 East 7
u 30 20 South 7
u 30 20 West 7
u 30 21 North 7
u 30 21 East 7
u 30 21 South 7
u 30 21 West 7
u 30 22 North 7
u 30 22 East 7
u 30 22 South 7
u 30 22 West 7
u 30 23 North 7
u 30 23 East 7
u 30 23 South 7
u 30 23 West 7
u 31 10 North 6
u 31 10 East 6
u 31 10 South 6
u 31 10 West 6
u 31 11 North 6
u 31 11 East 6
u 31 11 South 6
u 31 11 West 6
u 31 12 North 6
u 31 12 East 6
u 31 12 South 6
u 31 12 West 6
u 31 13 North 6
u 31 13 East 6
u 31 13 South 6
u 31 13 West 6
u 31 14 North 6
u 31 14 East 6
u 31 14 South 6
u 31 14 West 6
u 31 15 North 6
u 31 15 East 6
u 31 15 South 6
u 31 15 West 6
u 31 18 North 7
u 31 18 East 7
u 31 18 South 7
u 31 18 West 7
u 31 19 North 7
u 31 19 East 7
u 31 19 South 7
u 31 19 West 7
u 31 20 North 7
u 31 20 East 7
u 31 20 South 7
u 31 20 West 7
u 31 21 North 7
u 31 21 East 7
u 31 21 South 7
u 31 21 West 7
u 31 22 North 7
u 31 22 East 7
u 31 22 South 7
u 31 22 West 7
u 31 23 North 7
u 31 23 East 7
u 31 23 South 7
u 31 23 West 7
u 32 10 North 6
u 32 10 East 6
u 32 10 South 6
u 32 10 West 6
u 32 11 North 6
u 32 11 East 6
u 32 11 South 6
u 32 11 West 6
u 32 12 North 6
u 32 12 East 6
u 32 12 South 6
u 32 12 West 6
u 32 13 North 6
u 32 13 East 6
u 32 13 South 6
u 32 13 West 6
u 32 14 North 6
u 32 14 East 6
u 32 14 South 6
u 32 14 West 6
u 32 15 North 6
u 32 15 East 6
u 32 15 South 6
u 32 15 West 6
u 32 18 North 7
u 32 18 East 7
u 32 18 South 7
u 32 18 West 7
u 32 19 North 7
u 32 19 East 7
u 32 19 South 7
u 32 19 West 7
u 32 20 North 7
u 32 20 East 7
u 32 20 South 7
u 32 20 West 7
u 32 21 North 7
u 32 21 East 7
u 32 21 South 7
u 32 21 West 7
u 32 22 North 7
u 32 22 East 7
u 32 22 South 7
u 32 22 West 7
u 32 23 North 7
u 32 23 East 7
u 32 23 South 7
u 32 23 West 7
c Bathroom 320,321,322,323,324,325,326,327,328,329,330,331,460,461,462,463,464,465,466,467,468,469,470,471
c Kitchen 332,333,334,335,336,337,338,339,340,341,342,343,472,473,474,475,476,477,478,479,480,481,482,483,608,609,610,611,612,613,614,615,616,617,618,619,620,621,622,623,748,749,750,751,752,753,754,755,756,757,758,759,760,761,762,763,888,889,890,891,892,893,894,895,896,897,898,899,900,901,902,903,1028,1029,1030,1031,1032,1033,1034,1035,1036,1037,1038,1039,1040,1041,1042,1043
c Kitchen 352,353,354,355,356,357,358,359,360,361,362,363,492,493,494,495,496,497,498,499,500,501,502,503,632,633,634,635,636,637,638,639,640,641,642,643,644,645,646,647,772,773,774,775,776,777,778,779,780,781,782,783,784,785,786,787,912,913,914,915,916,917,918,919,920,921,922,923,924,925,926,927,1052,1053,1054,1055,1056,1057,1058,1059,1060,1061,1062,1063,1064,1065,1066,1067
c Bathroom 364,365,366,367,368,369,370,371,372,373,374,375,504,505,506,507,508,509,510,511,512,513,514,515
c Bedroom 600,601,602,603,604,605,606,607,740,741,742,743,744,745,746,747,880,881,882,883,884,885,886,887,1020,1021,1022,1023,1024,1025,1026,1027
c Bedroom 648,649,650,651,652,653,654,655,788,789,790,791,792,793,794,795,928,929,930,931,932,933,934,935,1068,1069,1070,1071,1072,1073,1074,1075
c Bedroom 1160,1161,1162,1163,1164,1165,1166,1167,1168,1169,1170,1171,1300,1301,1302,1303,1304,1305,1306,1307,1308,1309,1310,1311,1440,1441,1442,1443,1444,1445,1446,1447,1448,1449,1450,1451,1580,1581,1582,1583,1584,1585,1586,1587,1588,1589,1590,1591
c Kitchen 1172,1173,1174,1175,1176,1177,1178,1179,1180,1181,1182,1183,1312,1313,1314,1315,1316,1317,1318,1319,1320,1321,1322,1323,1452,1453,1454,1455,1456,1457,1458,1459,1460,1461,1462,1463,1592,1593,1594,1595,1596,1597,1598,1599,1600,1601,1602,1603,1732,1733,1734,1735,1736,1737,1738,1739,1742,1743,1872,1873,1874,1875,1878,1879
c Kitchen 1192,1193,1194,1195,1196,1197,1198,1199,1200,1201,1202,1203,1332,1333,1334,1335,1336,1337,1338,1339,1340,1341,1342,1343,1472,1473,1474,1475,1476,1477,1478,1479,1480,1481,1482,1483,1612,1613,1614,1615,1616,1617,1618,1619,1620,1621,1622,1623,1752,1755,1756,1757,1758,1759,1760,1761,1762,1763,1896,1899,1900,1901,1902,1903
c Bedroom 1204,1205,1206,1207,1208,1209,1210,1211,1212,1213,1214,1215,1344,1345,1346,1347,1348,1349,1350,1351,1352,1353,1354,1355,1484,1485,1486,1487,1488,1489,1490,1491,1492,1493,1494,1495,1624,1625,1626,1627,1628,1629,1630,1631,1632,1633,1634,1635
c Bathroom 1720,1721,1722,1723,1724,1725,1726,1727,1728,1729,1730,1731,1860,1861,1862,1863,1864,1865,1866,1867,1868,1869,1870,1871
c Bathroom 1764,1765,1766,1767,1768,1769,1770,1771,1772,1773,1774,1775,1904,1905,1906,1907,1908,1909,1910,1911,1912,1913,1914,1915
c Bathroom 1988,1989,1990,1991,1992,1993,1994,1995,1996,1997,1998,1999,2128,2129,2130,2131,2132,2133,2134,2135,2136,2137,2138,2139
c Kitchen 2000,2001,2002,2003,2004,2005,2006,2007,2008,2009,2010,2011,2012,2013,2014,2015,2140,2141,2142,2143,2144,2145,2146,2147,2148,2149,2150,2151,2152,2153,2154,2155,2280,2281,2282,2283,2284,2285,2286,2287,2288,2289,2290,2291,2292,2293,2294,2295,2420,2421,2422,2423,2424,2425,2426,2427,2428,2429,2430,2431,2432,2433,2434,2435,2560,2561,2562,2563,2564,2565,2566,2567,2568,2569,2570,2571,2572,2573,2574,2575,2700,2701,2702,2703,2704,2705,2706,2707,2708,2709,2710,2711,2712,2713,2714,2715,2840,2841,2842,2843,2844,2845,2846,2847,2848,2849,2850,2851,2852,2853,2854,2855
c Kitchen 2040,2041,2042,2043,2044,2045,2046,2047,2048,2049,2050,2051,2052,2053,2054,2055,2180,2181,2182,2183,2184,2185,2186,2187,2188,2189,2190,2191,2192,2193,2194,2195,2320,2321,2322,2323,2324,2325,2326,2327,2328,2329,2330,2331,2332,2333,2334,2335,2460,2461,2462,2463,2464,2465,2466,2467,2468,2469,2470,2471,2472,2473,2474,2475,2600,2601,2602,2603,2604,2605,2606,2607,2608,2609,2610,2611,2612,2613,2614,2615,2740,2741,2742,2743,2744,2745,2746,2747,2748,2749,2750,2751,2752,2753,2754,2755,2880,2881,2882,2883,2884,2885,2886,2887,2888,2889,2890,2891,2892,2893,2894,2895
c Bathroom 2056,2057,2058,2059,2060,2061,2062,2063,2064,2065,2066,2067,2196,2197,2198,2199,2200,2201,2202,2203,2204,2205,2206,2207
c Bedroom 2268,2269,2270,2271,2272,2273,2274,2275,2276,2277,2278,2279,2408,2409,2410,2411,2412,2413,2414,2415,2416,2417,2418,2419,2548,2549,2550,2551,2552,2553,2554,2555,2556,2557,2558,2559,2688,2689,2690,2691,2692,2693,2694,2695,2696,2697,2698,2699,2828,2829,2830,2831,2832,2833,2834,2835,2836,2837,2838,2839
c Bedroom 2336,2337,2338,2339,2340,2341,2342,2343,2344,2345,2346,2347,2476,2477,2478,2479,2480,2481,2482,2483,2484,2485,2486,2487,2616,2617,2618,2619,2620,2621,2622,2623,2624,2625,2626,2627,2756,2757,2758,2759,2760,2761,2762,2763,2764,2765,2766,2767,2896,2897,2898,2899,2900,2901,2902,2903,2904,2905,2906,2907
c Bathroom 2980,2981,2982,2983,2984,2985,2986,2987,2988,2989,2990,2991,3120,3121,3122,3123,3124,3125,3126,3127,3128,3129,3130,3131
c Kitchen 2992,2993,2994,2995,2997,2998,3132,3133,3134,3135,3136,3137,3138,3139,3141,3142,3272,3273,3274,3275,3276,3277,3278,3279,3280,3281,3282,3283,3412,3413,3414,3415,3416,3417,3418,3419,3420,3421,3422,3423,3552,3553,3554,3555,3556,3557,3558,3559,3560,3561,3562,3563,3692,3693,3694,3695,3696,3697,3698,3699,3700,3701,3702,3703
c Kitchen 3016,3017,3020,3021,3022,3023,3152,3153,3156,3157,3158,3159,3160,3161,3162,3163,3292,3293,3294,3295,3296,3297,3298,3299,3300,3301,3302,3303,3432,3433,3434,3435,3436,3437,3438,3439,3440,3441,3442,3443,3572,3573,3574,3575,3576,3577,3578,3579,3580,3581,3582,3583,3712,3713,3714,3715,3716,3717,3718,3719,3720,3721,3722,3723
c Bathroom 3024,3025,3026,3027,3028,3029,3030,3031,3032,3033,3034,3035,3164,3165,3166,3167,3168,3169,3170,3171,3172,3173,3174,3175
c Bedroom 3260,3261,3262,3263,3264,3265,3266,3267,3268,3269,3270,3271,3400,3401,3402,3403,3404,3405,3406,3407,3408,3409,3410,3411,3540,3541,3542,3543,3544,3545,3546,3547,3548,3549,3550,3551,3680,3681,3682,3683,3684,3685,3686,3687,3688,3689,3690,3691
c Bedroom 3304,3305,3306,3307,3308,3309,3310,3311,3312,3313,3314,3315,3444,3445,3446,3447,3448,3449,3450,3451,3452,3453,3454,3455,3584,3585,3586,3587,3588,3589,3590,3591,3592,3593,3594,3595,3724,3725,3726,3727,3728,3729,3730,3731,3732,3733,3734,3735
c Bedroom 3820,3821,3822,3823,3824,3825,3826,3827,3960,3961,3962,3963,3964,3965,3966,3967,4100,4101,4102,4103,4104,4105,4106,4107,4240,4241,4242,4243,4244,4245,4246,4247
c Kitchen 3828,3829,3830,3831,3832,3833,3834,3835,3836,3837,3838,3839,3840,3841,3842,3843,3968,3969,3970,3971,3972,3973,3974,3975,3976,3977,3978,3979,3980,3981,3982,3983,4108,4109,4110,4111,4112,4113,4114,4115,4116,4117,4118,4119,4120,4121,4122,4123,4248,4249,4250,4251,4252,4253,4254,4255,4256,4257,4258,4259,4260,4261,4262,4263,4392,4393,4394,4395,4396,4397,4398,4399,4400,4401,4402,4403,4532,4533,4534,4535,4536,4537,4538,4539,4540,4541,4542,4543
c Kitchen 3852,3853,3854,3855,3856,3857,3858,3859,3860,3861,3862,3863,3864,3865,3866,3867,3992,3993,3994,3995,3996,3997,3998,3999,4000,4001,4002,4003,4004,4005,4006,4007,4132,4133,4134,4135,4136,4137,4138,4139,4140,4141,4142,4143,4144,4145,4146,4147,4272,4273,4274,4275,4276,4277,4278,4279,4280,4281,4282,4283,4284,4285,4286,4287,4412,4413,4414,4415,4416,4417,4418,4419,4420,4421,4422,4423,4552,4553,4554,4555,4556,4557,4558,4559,4560,4561,4562,4563
c Bedroom 3868,3869,3870,3871,3872,3873,3874,3875,4008,4009,4010,4011,4012,4013,4014,4015,4148,4149,4150,4151,4152,4153,4154,4155,4288,4289,4290,4291,4292,4293,4294,4295
c Bathroom 4380,4381,4382,4383,4384,4385,4386,4387,4388,4389,4390,4391,4520,4521,4522,4523,4524,4525,4526,4527,4528,4529,4530,4531
c Bathroom 4424,4425,4426,4427,4428,4429,4430,4431,4432,4433,4434,4435,4564,4565,4566,4567,4568,4569,4570,4571,4572,4573,4574,4575
";
    }
}
