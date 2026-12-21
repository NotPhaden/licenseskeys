--- a/src/NovexProjects/MainWindow.xaml.cs
+++ b/src/NovexProjects/MainWindow.xaml.cs
@@
         var temp = Path.Combine(_root, app.Id + ".download"); var staging = Path.Combine(_root, app.Id + ".staging"); var backup = installDir + ".old";
+        // Ensure the parent folder exists before Directory.Move(staging, installDir).
+        // Otherwise Windows throws: "Could not find a part of the path".
+        Directory.CreateDirectory(Path.GetDirectoryName(installDir)!);
