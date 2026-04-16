import DashboardLayout from "@/components/DashboardLayout";
import { FileText, Briefcase, TrendingUp, ArrowRight } from "lucide-react";
import { Button } from "@/components/ui/button";
import { Link } from "react-router-dom";
import { motion } from "framer-motion";

const stats = [
  { label: "Total Applications", value: "12", icon: Briefcase, change: "+3 this week" },
  { label: "Resumes Generated", value: "8", icon: FileText, change: "+2 this week" },
  { label: "Avg Match Score", value: "92%", icon: TrendingUp, change: "+5% improvement" },
];

const recentApps = [
  { title: "Senior Frontend Engineer", company: "Google", date: "2 hours ago", status: "Tailored" },
  { title: "Staff Engineer", company: "Stripe", date: "1 day ago", status: "Tailored" },
  { title: "Full Stack Developer", company: "Vercel", date: "3 days ago", status: "Draft" },
  { title: "React Developer", company: "Meta", date: "5 days ago", status: "Tailored" },
];

export default function Dashboard() {
  return (
    <DashboardLayout>
      <div className="max-w-5xl">
        <div className="flex flex-col sm:flex-row sm:items-center justify-between gap-4 mb-8">
          <div>
            <h1 className="text-xl sm:text-2xl font-bold">Welcome back, John 👋</h1>
            <p className="text-muted-foreground text-sm mt-1">Here's what's happening with your applications.</p>
          </div>
          <Link to="/apply"><Button variant="hero" size="sm">New Application <ArrowRight className="ml-1 h-4 w-4" /></Button></Link>
        </div>

        {/* Stats */}
        <div className="grid grid-cols-1 sm:grid-cols-2 md:grid-cols-3 gap-4 mb-8">
          {stats.map((s, i) => (
            <motion.div key={s.label} className="glass-card p-4 sm:p-5" initial={{ opacity: 0, y: 20 }} animate={{ opacity: 1, y: 0 }} transition={{ delay: i * 0.1 }}>
              <div className="flex items-center justify-between mb-3">
                <span className="text-sm text-muted-foreground">{s.label}</span>
                <div className="w-9 h-9 rounded-lg bg-primary/10 flex items-center justify-center">
                  <s.icon className="h-4 w-4 text-primary" />
                </div>
              </div>
              <div className="text-2xl sm:text-3xl font-bold">{s.value}</div>
              <div className="text-xs text-secondary mt-1">{s.change}</div>
            </motion.div>
          ))}
        </div>

        {/* Recent */}
        <div className="glass-card">
          <div className="p-4 sm:p-5 border-b border-border/30">
            <h2 className="text-lg font-semibold">Recent Applications</h2>
          </div>
          <div className="divide-y divide-border/30">
            {recentApps.map((app) => (
              <div key={app.title + app.company} className="p-4 sm:p-5 flex items-center justify-between hover:bg-muted/30 transition-colors">
                <div className="min-w-0 flex-1 mr-3">
                  <div className="font-medium text-sm truncate">{app.title}</div>
                  <div className="text-xs text-muted-foreground">{app.company} · {app.date}</div>
                </div>
                <span className={`text-xs px-2.5 py-1 rounded-full font-medium shrink-0 ${
                  app.status === "Tailored" ? "bg-primary/15 text-primary" : "bg-muted text-muted-foreground"
                }`}>{app.status}</span>
              </div>
            ))}
          </div>
        </div>
      </div>
    </DashboardLayout>
  );
}
