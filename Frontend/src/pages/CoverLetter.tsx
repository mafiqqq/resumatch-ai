import DashboardLayout from "@/components/DashboardLayout";
import { Button } from "@/components/ui/button";
import { useState } from "react";
import { RefreshCw, Download, Loader2 } from "lucide-react";
import { toast } from "@/hooks/use-toast";

const mockCoverLetter = `Dear Hiring Manager,

I am writing to express my strong interest in the Senior Frontend Engineer position at Google. With over 5 years of experience building high-performance web applications using React, TypeScript, and modern JavaScript frameworks, I am confident in my ability to contribute meaningfully to your team.

In my current role at TechCorp Inc., I led a comprehensive frontend migration from jQuery to React/TypeScript that reduced page load times by 40% across 12 product pages. I also architected a real-time analytics dashboard using React, D3.js, and WebSockets that now serves 500+ daily active users across 3 teams.

Beyond technical contributions, I am deeply committed to team growth and engineering excellence. I mentored 3 junior developers on React best practices and established PR review workflows that reduced our bug rate by 25%. I also implemented CI/CD pipelines using GitHub Actions, achieving 95% test coverage.

I am particularly excited about Google's commitment to building accessible, performant web experiences at scale. I would welcome the opportunity to bring my expertise in frontend architecture, performance optimization, and team leadership to your organization.

Thank you for considering my application. I look forward to the opportunity to discuss how my skills and experience align with your team's goals.

Sincerely,
John Doe`;

export default function CoverLetter() {
  const [content, setContent] = useState(mockCoverLetter);
  const [regenerating, setRegenerating] = useState(false);

  const handleRegenerate = () => {
    setRegenerating(true);
    setTimeout(() => {
      setRegenerating(false);
      toast({ title: "Cover letter regenerated!", description: "A fresh version has been created." });
    }, 2000);
  };

  const handleDownload = () => {
    const blob = new Blob([content], { type: "text/plain" });
    const url = URL.createObjectURL(blob);
    const a = document.createElement("a");
    a.href = url;
    a.download = "cover-letter.txt";
    a.click();
    URL.revokeObjectURL(url);
    toast({ title: "Downloaded!", description: "Your cover letter has been saved." });
  };

  return (
    <DashboardLayout>
      <div className="max-w-3xl">
        <div className="flex items-center justify-between mb-8">
          <div>
            <h1 className="text-2xl font-bold">Cover Letter</h1>
            <p className="text-muted-foreground text-sm mt-1">AI-generated and fully editable.</p>
          </div>
          <div className="flex gap-3">
            <Button variant="outline" size="sm" onClick={handleRegenerate} disabled={regenerating}>
              {regenerating ? <Loader2 className="h-4 w-4 animate-spin mr-1" /> : <RefreshCw className="h-4 w-4 mr-1" />}
              Regenerate
            </Button>
            <Button variant="hero" size="sm" onClick={handleDownload}>
              <Download className="h-4 w-4 mr-1" /> Download
            </Button>
          </div>
        </div>

        <div className="glass-card p-6">
          <textarea
            value={content}
            onChange={(e) => setContent(e.target.value)}
            rows={24}
            className="w-full bg-transparent text-sm text-foreground leading-relaxed focus:outline-none resize-none"
          />
        </div>
      </div>
    </DashboardLayout>
  );
}
