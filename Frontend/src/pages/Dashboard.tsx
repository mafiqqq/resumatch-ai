import DashboardLayout from "@/components/DashboardLayout";
import { FileText, Briefcase, TrendingUp, ArrowRight } from "lucide-react";
import { Button } from "@/components/ui/button";
import { Link } from "react-router-dom";
import { motion } from "framer-motion";
import RecentApplicationsList from "@/components/dashboard/RecentApplicationsList";
import { UsageBadge } from "@/components/UsageBadge";

const stats = [
  { label: "Total Applications", value: "12", icon: Briefcase, change: "+3 this week" },
  { label: "Resumes Generated", value: "8", icon: FileText, change: "+2 this week" },
  { label: "Avg Match Score", value: "92%", icon: TrendingUp, change: "+5% improvement" },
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
          <div className="flex items-center gap-3">
            <UsageBadge />
            <Link to="/apply"><Button variant="hero" size="sm">New Application <ArrowRight className="ml-1 h-4 w-4" /></Button></Link>
          </div>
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

        {/* Recent Applications */}
        <div className="mb-4 flex items-center justify-between">
          <h2 className="text-lg font-semibold">Recent Applications</h2>
        </div>
        <RecentApplicationsList />
      </div>
    </DashboardLayout>
  );
}
