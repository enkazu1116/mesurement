// Simple file download helper (ES module)
//
// Usage (Blazor):
//   var mod = await JS.InvokeAsync<IJSObjectReference>("import", "/js/downloadHelper.js");
//   await mod.InvokeVoidAsync("downloadText", "a.csv", csvText, "text/csv;charset=utf-8;");

export function downloadText(filename, content, contentType) {
  const blob = new Blob([content ?? ""], { type: contentType || "text/plain;charset=utf-8;" });
  const url = URL.createObjectURL(blob);
  try {
    const a = document.createElement("a");
    a.href = url;
    a.download = filename || "download.txt";
    a.style.display = "none";
    document.body.appendChild(a);
    a.click();
    a.remove();
  } finally {
    URL.revokeObjectURL(url);
  }
}
