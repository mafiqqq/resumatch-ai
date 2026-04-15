import DashboardLayout from "@/components/DashboardLayout";
import { Button } from "@/components/ui/button";
import { useState } from "react";
import { Sparkles, Link as LinkIcon, Loader2 } from "lucide-react";
import { useNavigate } from "react-router-dom";

export default function Apply() {
  const [jobDesc, setJobDesc] = useState("");
  const [jobUrl, setJobUrl] = useState("");
  const [loading, setLoading] = useState(false);
  const navigate = useNavigate();

  const handleAnalyze = () => {
    setLoading(true);
    setTimeout(() => {
      setLoading(false);
      navigate("/results");
    }, 2000);
  };

  return (
    <DashboardLayout>
      <div className="max-w-3xl">
        <div className="mb-8">
          <h1 className="text-2xl font-bold">New Application</h1>
          <p className="text-muted-foreground text-sm mt-1">Paste a job description and let our AI tailor your resume.</p>
        </div>

        <div className="glass-card p-6 mb-4">
          <label className="text-sm font-semibold mb-2 block">Job Description</label>
          <textarea
            value={jobDesc}
            onChange={(e) => setJobDesc(e.target.value)}
            rows={12}
            placeholder="Paste the full job description here…"
            className="w-full bg-muted/50 rounded-xl border border-border/50 p-4 text-sm text-foreground focus:outline-none focus:ring-2 focus:ring-primary/50 resize-none"
          />
        </div>

        <div className="glass-card p-6 mb-6">
          <label className="text-sm font-semibold mb-2 flex items-center gap-2">
            <LinkIcon className="h-4 w-4 text-muted-foreground" /> Or paste a job URL
          </label>
          <input
            value={jobUrl}
            onChange={(e) => setJobUrl(e.target.value)}
            placeholder="https://jobs.example.com/senior-engineer"
            className="w-full bg-muted/50 rounded-xl border border-border/50 px-4 py-3 text-sm text-foreground focus:outline-none focus:ring-2 focus:ring-primary/50"
          />
        </div>

        <Button variant="hero" size="lg" onClick={handleAnalyze} disabled={loading || (!jobDesc && !jobUrl)} className="w-full">
          {loading ? (
            <><Loader2 className="h-5 w-5 animate-spin mr-2" /> Analyzing Job…</>
          ) : (
            <><Sparkles className="h-5 w-5 mr-2" /> Analyze Job & Tailor Resume</>
          )}
        </Button>
      </div>
    </DashboardLayout>
  );
}
