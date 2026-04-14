import DashboardLayout from "@/components/DashboardLayout";
import { Button } from "@/components/ui/button";
import { Download, FileText, Eye, Briefcase, Building2 } from "lucide-react";
import { Link } from "react-router-dom";
import { motion } from "framer-motion";
import { toast } from "@/hooks/use-toast";

const applicationData = {
  role: "Senior Frontend Engineer",
  company: "Google",
  appliedDate: "April 12, 2026",
  status: "Tailored",
};

export default function Results() {
  const handleDownloadResume = () => {
    toast({ title: "Resume downloaded!", description: "Your tailored resume has been saved." });
  };

  const handleDownloadCoverLetter = () => {
    toast({ title: "Cover letter downloaded!", description: "Your cover letter has been saved." });
  };

  return (
    <DashboardLayout>
      <div className="max-w-3xl">
        <div className="mb-8">
          <h1 className="text-2xl font-bold">Application Results</h1>
          <p className="text-muted-foreground text-sm mt-1">Your AI-tailored documents are ready.</p>
        </div>

        {/* Role Info Card */}
        <motion.div
          className="glass-card p-6 mb-6 gradient-border"
          initial={{ opacity: 0, y: 20 }}
          animate={{ opacity: 1, y: 0 }}
        >
          <div className="flex items-start gap-4">
            <div className="w-12 h-12 rounded-xl gradient-bg flex items-center justify-center shrink-0">
              <Briefcase className="h-6 w-6 text-primary-foreground" />
            </div>
            <div className="flex-1">
              <div className="flex items-center gap-2 mb-1">
                <h2 className="text-xl font-bold">{applicationData.role}</h2>
                <span className="text-xs px-2.5 py-1 rounded-full font-medium bg-primary/15 text-primary">
                  {applicationData.status}
                </span>
              </div>
              <div className="flex items-center gap-2 text-muted-foreground text-sm">
                <Building2 className="h-4 w-4" />
                <span>{applicationData.company}</span>
                <span className="text-border">·</span>
                <span>Applied {applicationData.appliedDate}</span>
              </div>
            </div>
          </div>
        </motion.div>

        {/* Action Cards */}
        <div className="grid grid-cols-1 md:grid-cols-2 gap-4">
          <motion.div
            className="glass-card p-6 flex flex-col items-center text-center"
            initial={{ opacity: 0, y: 20 }}
            animate={{ opacity: 1, y: 0 }}
            transition={{ delay: 0.1 }}
          >
            <div className="w-14 h-14 rounded-2xl bg-primary/10 flex items-center justify-center mb-4">
              <FileText className="h-7 w-7 text-primary" />
            </div>
            <h3 className="font-semibold mb-1">Tailored Resume</h3>
            <p className="text-muted-foreground text-xs mb-4">
              Your resume has been optimized for this role.
            </p>
            <div className="flex gap-2 w-full">
              <Button variant="outline" size="sm" className="flex-1" onClick={handleDownloadResume}>
                <Eye className="h-4 w-4 mr-1" /> View
              </Button>
              <Button variant="hero" size="sm" className="flex-1" onClick={handleDownloadResume}>
                <Download className="h-4 w-4 mr-1" /> Download
              </Button>
            </div>
          </motion.div>

          <motion.div
            className="glass-card p-6 flex flex-col items-center text-center"
            initial={{ opacity: 0, y: 20 }}
            animate={{ opacity: 1, y: 0 }}
            transition={{ delay: 0.2 }}
          >
            <div className="w-14 h-14 rounded-2xl bg-secondary/10 flex items-center justify-center mb-4">
              <FileText className="h-7 w-7 text-secondary" />
            </div>
            <h3 className="font-semibold mb-1">Cover Letter</h3>
            <p className="text-muted-foreground text-xs mb-4">
              A personalized cover letter for this application.
            </p>
            <div className="flex gap-2 w-full">
              <Link to="/cover-letter" className="flex-1">
                <Button variant="outline" size="sm" className="w-full">
                  <Eye className="h-4 w-4 mr-1" /> View
                </Button>
              </Link>
              <Button variant="hero" size="sm" className="flex-1" onClick={handleDownloadCoverLetter}>
                <Download className="h-4 w-4 mr-1" /> Download
              </Button>
            </div>
          </motion.div>
        </div>
      </div>
    </DashboardLayout>
  );
}
