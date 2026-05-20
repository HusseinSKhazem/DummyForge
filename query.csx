#!/usr/bin/env dotnet-script
#r "nuget: Microsoft.Data.Sqlite, 9.0.0"
using Microsoft.Data.Sqlite;
var conn = new SqliteConnection("Data Source=src/DummyForge.Web/dummyforge.db");
conn.Open();
var cmd = conn.CreateCommand();
cmd.CommandText = "SELECT c.Slug, e.Method, e.Path, e.UseAiResponse, e.AiHint FROM Collections c JOIN Endpoints e ON e.CollectionId = c.Id";
var r = cmd.ExecuteReader();
while (r.Read()) Console.WriteLine($"slug={r[0]} | {r[1]} {r[2]} | AI={r[3]} | hint={r[4]}");
conn.Close();
