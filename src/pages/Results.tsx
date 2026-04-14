import DashboardLayout from "@/components/DashboardLayout";
import { Button } from "@/components/ui/button";
import { useState } from "react";
import { Check, X, CheckCheck, FileText, ArrowRight } from "lucide-react";
import { Link } from "react-router-dom";
import { motion } from "framer-motion";

type BulletStatus = "added" | "removed" | "changed";

interface DiffBullet {
  id: string;
  original: string;
  tailored: string;
  status: BulletStatus;
  accepted: boolean | null;
}

const mockBullets: DiffBullet[] = [
  { id: "1", original: "Led migration of legacy jQuery codebase to React, improving load time by 40%", tailored: "Led frontend migration from jQuery to React/TypeScript, reducing page load times by 40% and improving Core Web Vitals scores across 12 product pages", status: "changed", accepted: null },
  { id: "2", original: "Mentored 3 junior developers and established code review processes", tailored: "Mentored 3 junior developers on React best practices and established PR review workflows, reducing bug rate by 25%", status: "changed", accepted: null },
  { id: "3", original: "", tailored: "Implemented CI/CD pipelines using GitHub Actions, achieving 95% test coverage and reducing deployment time from 2 hours to 15 minutes", status: "added", accepted: null },
  { id: "4", original: "Managed office supply inventory and ordering", tailored: "", status: "removed", accepted: null },
  { id: "5", original: "Built internal dashboard with basic charts", tailored: "Architected real-time analytics dashboard using React, D3.js, and WebSockets, serving 500+ daily active users across 3 teams", status: "changed", accepted: null },
  { id: "6", original: "", tailored: "Collaborated with product and design teams in an Agile environment, delivering features 20% ahead of sprint deadlines", status: "added", accepted: null },
];

const statusConfig = {
  added: { label: "Added", bg: "bg-emerald-500/15", text: "text-emerald-400", border: "border-emerald-500/30" },
  removed: { label: "Removed", bg: "bg-destructive/15", text: "text-red-400", border: "border-destructive/30" },
  changed: { label: "Changed", bg: "bg-amber-500/15", text: "text-amber-400", border: "border-amber-500/30" },
};

export default function Results() {
  const [bullets, setBullets] = useState(mockBullets);

  const accept = (id: string) => setBullets(bullets.map((b) => b.id === id ? { ...b, accepted: true } : b));
  const reject = (id: string) => setBullets(bullets.map((b) => b.id === id ? { ...b, accepted: false } : b));
  const acceptAll = () => setBullets(bullets.map((b) => ({ ...b, accepted: true })));

  return (
    <DashboardLayout>
      <div className="max-w-6xl">
        <div className="flex items-center justify-between mb-6">
          <div>
            <h1 className="text-2xl font-bold">AI Results</h1>
            <p className="text-muted-foreground text-sm mt-1">Review the AI-tailored changes to your resume.</p>
          </div>
          <div className="flex gap-3">
            <Button variant="outline" size="sm" onClick={acceptAll}><CheckCheck className="h-4 w-4 mr-1" /> Accept All</Button>
            <Link to="/cover-letter"><Button variant="hero" size="sm"><FileText className="h-4 w-4 mr-1" /> Generate Cover Letter</Button></Link>
          </div>
        </div>

        {/* AI Summary */}
        <motion.div className="glass-card p-5 mb-6 gradient-border" initial={{ opacity: 0, y: 20 }} animate={{ opacity: 1, y: 0 }}>
          <div className="flex items-center gap-2 mb-2">
            <div className="w-6 h-6 rounded-md gradient-bg flex items-center justify-center"><Check className="h-3 w-3 text-primary-foreground" /></div>
            <span className="text-sm font-semibold">AI Analysis Summary</span>
          </div>
          <p className="text-sm text-muted-foreground">
            Your resume has been optimized for the <strong className="text-foreground">Senior Frontend Engineer</strong> role at <strong className="text-foreground">Google</strong>.
            We strengthened 3 bullets with quantified impact, added 2 new relevant achievements, and removed 1 irrelevant entry. Match score: <span className="text-secondary font-bold">92%</span>
          </p>
        </motion.div>

        {/* Diff view */}
        <div className="space-y-3">
          {bullets.map((bullet, i) => {
            const cfg = statusConfig[bullet.status];
            return (
              <motion.div key={bullet.id} className={`glass-card p-4 border ${bullet.accepted === true ? "border-emerald-500/30" : bullet.accepted === false ? "border-destructive/30 opacity-50" : "border-border/30"}`}
                initial={{ opacity: 0, x: -20 }} animate={{ opacity: 1, x: 0 }} transition={{ delay: i * 0.05 }}>
                <div className="flex items-start justify-between gap-4">
                  <div className="flex-1 grid grid-cols-1 md:grid-cols-2 gap-4">
                    {/* Original */}
                    <div>
                      <span className="text-[10px] uppercase tracking-wider text-muted-foreground font-semibold mb-1 block">Original</span>
                      <p className={`text-sm ${bullet.status === "added" ? "text-muted-foreground/40 italic" : "text-foreground"}`}>
                        {bullet.original || "— No original bullet —"}
                      </p>
                    </div>
                    {/* Tailored */}
                    <div>
                      <span className="text-[10px] uppercase tracking-wider text-muted-foreground font-semibold mb-1 block">Tailored</span>
                      <p className={`text-sm ${bullet.status === "removed" ? "text-muted-foreground/40 italic line-through" : "text-foreground"}`}>
                        {bullet.tailored || "— Removed —"}
                      </p>
                    </div>
                  </div>
                  <div className="flex items-center gap-2 shrink-0">
                    <span className={`text-[10px] px-2 py-0.5 rounded-full font-semibold ${cfg.bg} ${cfg.text}`}>{cfg.label}</span>
                    {bullet.accepted === null && (
                      <>
                        <button onClick={() => accept(bullet.id)} className="p-1.5 rounded-lg hover:bg-emerald-500/15 text-muted-foreground hover:text-emerald-400 transition-colors"><Check className="h-4 w-4" /></button>
                        <button onClick={() => reject(bullet.id)} className="p-1.5 rounded-lg hover:bg-destructive/15 text-muted-foreground hover:text-red-400 transition-colors"><X className="h-4 w-4" /></button>
                      </>
                    )}
                    {bullet.accepted === true && <span className="text-[10px] text-emerald-400 font-semibold">Accepted</span>}
                    {bullet.accepted === false && <span className="text-[10px] text-red-400 font-semibold">Rejected</span>}
                  </div>
                </div>
              </motion.div>
            );
          })}
        </div>

        <div className="mt-8 text-center">
          <Link to="/cover-letter">
            <Button variant="hero" size="lg"><FileText className="h-5 w-5 mr-2" /> Generate Cover Letter <ArrowRight className="h-5 w-5 ml-2" /></Button>
          </Link>
        </div>
      </div>
    </DashboardLayout>
  );
}
