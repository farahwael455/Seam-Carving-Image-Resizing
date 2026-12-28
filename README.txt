SEAM CARVING

Run the app
  Open SeamCarving.sln in Visual Studio and press F5.
  For the report's timings, choose Release and run with Ctrl+F5.

Run the tests
  Open SeamCarving.Tests\SeamCarving.Tests.csproj and press F5.
  It finds the "Test Cases" folder by itself.

Changes to the course template
  SeamCarvingAlgorithms.cs  the six functions (and two small helpers)
  MainForm.cs               btnZGraph_Click, and one line that adds the bonus row
  Timing.cs                 new: DP and DAG measurements for the graph
  BonusAlgorithms.cs        new: forward energy, optimal order, protect/remove marks
  MainForm.Bonus.cs         new: the bonus controls
  SeamCarving.csproj        lists the three new files

In the template, Carve (DAG) changes the width only, and Carve continues from the
current result. Press Reset before comparing DP with DAG.
