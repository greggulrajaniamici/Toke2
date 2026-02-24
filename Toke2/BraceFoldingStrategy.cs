using ICSharpCode.AvalonEdit.Document;
using ICSharpCode.AvalonEdit.Folding;
using System.Collections.Generic;

namespace Toke2;

public class BraceFoldingStrategy
{
    public void UpdateFoldings(FoldingManager manager, TextDocument document)
    {
        try
        {
            var newFoldings = new List<NewFolding>();
            var stack = new Stack<int>();

            for (int i = 0; i < document.TextLength; i++)
            {
                char c = document.GetCharAt(i);
                if (c == '{' || c == '[')
                {
                    stack.Push(i);
                }
                else if (c == '}' || c == ']')
                {
                    if (stack.Count > 0)
                    {
                        int start = stack.Pop();
                        var startLine = document.GetLineByOffset(start);
                        var endLine = document.GetLineByOffset(i);
                        
                        if (startLine.LineNumber < endLine.LineNumber)
                        {
                            newFoldings.Add(new NewFolding(start, i + 1));
                        }
                    }
                }
            }

            manager.UpdateFoldings(newFoldings, -1);
        }
        catch
        {
            // Silently fail if folding update encounters an error
        }
    }
}


