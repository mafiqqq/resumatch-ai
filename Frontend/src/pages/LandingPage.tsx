import { motion } from "framer-motion";
import { ArrowRight, FileText, Sparkles, Target, UserCircle, ClipboardPaste, Zap, Star, Sun, Moon } from "lucide-react";
import { Button } from "@/components/ui/button";
import { Link } from "react-router-dom";
import { useTheme } from "@/context/ThemeContext";

const fadeUp = {
  hidden: { opacity: 0, y: 30 },
  visible: (i: number) => ({ opacity: 1, y: 0, transition: { delay: i * 0.1, duration: 0.5 } }),
};

const features = [
  { icon: Sparkles, title: "AI Resume Tailoring", desc: "Our AI analyzes job descriptions and rewrites your resume bullets to perfectly match requirements." },
  { icon: FileText, title: "Cover Letter Generation", desc: "Generate compelling, personalized cover letters in seconds — no more writer's block." },
  { icon: Target, title: "Smart Job Matching", desc: "See how well your profile matches each job with an instant compatibility score." },
];

const steps = [
  { icon: UserCircle, step: "01", title: "Add Your Profile", desc: "Input your experience, skills, and career summary once." },
  { icon: ClipboardPaste, step: "02", title: "Paste Job Description", desc: "Drop in a job posting or URL and let our AI analyze it." },
  { icon: Zap, step: "03", title: "Get Tailored Results", desc: "Review AI-optimized bullets, accept changes, and export." },
];

const testimonials = [
  { name: "Sarah K.", role: "Software Engineer", text: "ResuMatch helped me land 3 interviews in my first week. The AI rewrites are incredibly natural.", rating: 5 },
  { name: "James L.", role: "Product Manager", text: "I was skeptical but the cover letters are better than what I'd write myself. Game changer.", rating: 5 },
  { name: "Priya M.", role: "Data Scientist", text: "The diff view is genius — I can see exactly what changed and why. Saved me hours per application.", rating: 5 },
];

export default function LandingPage() {
  const { dark, toggleTheme } = useTheme();

  return (
    <div className="min-h-screen bg-background overflow-hidden">
      {/* Nav */}
      <nav className="fixed top-0 w-full z-50 border-b border-border/50 bg-background/80 backdrop-blur-xl">
        <div className="container flex h-16 items-center justify-between px-4">
          <Link to="/" className="text-xl font-bold gradient-text">ResuMatch</Link>
          <div className="flex items-center gap-2 sm:gap-3">
            <button
              onClick={toggleTheme}
              className="p-2 rounded-lg hover:bg-muted transition-colors text-muted-foreground"
              aria-label="Toggle theme"
            >
              {dark ? <Sun className="h-4 w-4" /> : <Moon className="h-4 w-4" />}
            </button>
            <Link to="/login"><Button variant="ghost" size="sm">Sign In</Button></Link>
            <Link to="/register"><Button variant="hero" size="sm" className="hidden sm:inline-flex">Get Started <ArrowRight className="ml-1 h-4 w-4" /></Button></Link>
          </div>
        </div>
      </nav>

      {/* Hero */}
      <section className="pt-28 sm:pt-32 pb-16 sm:pb-20 relative">
        <div className="absolute inset-0 overflow-hidden">
          <div className="absolute top-1/4 left-1/4 w-64 sm:w-96 h-64 sm:h-96 bg-primary/10 rounded-full blur-3xl" />
          <div className="absolute bottom-1/4 right-1/4 w-64 sm:w-96 h-64 sm:h-96 bg-secondary/10 rounded-full blur-3xl" />
        </div>
        <div className="container relative z-10 text-center max-w-4xl mx-auto px-4">
          <motion.div initial="hidden" animate="visible" variants={fadeUp} custom={0}>
            <span className="inline-block px-4 py-1.5 rounded-full text-xs font-medium border border-primary/30 bg-primary/10 text-primary mb-6">
              Powered by AI Agents
            </span>
          </motion.div>
          <motion.h1 className="text-3xl sm:text-5xl md:text-7xl font-extrabold tracking-tight leading-tight mb-6" initial="hidden" animate="visible" variants={fadeUp} custom={1}>
            Tailor Your Resume to <br className="hidden sm:block" /><span className="gradient-text">Every Job in Seconds</span>
          </motion.h1>
          <motion.p className="text-base sm:text-lg md:text-xl text-muted-foreground max-w-2xl mx-auto mb-8 sm:mb-10 px-2" initial="hidden" animate="visible" variants={fadeUp} custom={2}>
            Two AI agents work together — one rewrites your resume, the other crafts your cover letter. Apply smarter, not harder.
          </motion.p>
          <motion.div className="flex flex-col sm:flex-row gap-3 sm:gap-4 justify-center px-4" initial="hidden" animate="visible" variants={fadeUp} custom={3}>
            <Link to="/register"><Button variant="hero" size="lg" className="w-full sm:w-auto">Get Started Free <ArrowRight className="ml-2 h-5 w-5" /></Button></Link>
            <Link to="/results"><Button variant="hero-outline" size="lg" className="w-full sm:w-auto">See Demo</Button></Link>
          </motion.div>

          {/* Mock dashboard preview */}
          <motion.div className="mt-12 sm:mt-16 glass-card p-2 max-w-3xl mx-auto hidden sm:block" initial={{ opacity: 0, y: 50 }} animate={{ opacity: 1, y: 0 }} transition={{ delay: 0.5, duration: 0.7 }}>
            <div className="bg-card rounded-lg p-6 space-y-4">
              <div className="flex items-center gap-3 mb-4">
                <div className="w-3 h-3 rounded-full bg-destructive/60" />
                <div className="w-3 h-3 rounded-full bg-secondary/60" />
                <div className="w-3 h-3 rounded-full bg-primary/60" />
                <span className="text-xs text-muted-foreground ml-2">ResuMatch Dashboard</span>
              </div>
              <div className="grid grid-cols-3 gap-3">
                {["12 Applications", "8 Resumes", "92% Match"].map((s) => (
                  <div key={s} className="bg-muted rounded-lg p-3 text-center">
                    <div className="text-lg font-bold text-foreground">{s.split(" ")[0]}</div>
                    <div className="text-xs text-muted-foreground">{s.split(" ").slice(1).join(" ")}</div>
                  </div>
                ))}
              </div>
              <div className="space-y-2">
                {["Senior Frontend Engineer — Google", "Staff Engineer — Stripe", "Full Stack Dev — Vercel"].map((j) => (
                  <div key={j} className="bg-muted/50 rounded-lg p-3 flex justify-between items-center">
                    <span className="text-sm">{j}</span>
                    <span className="text-xs px-2 py-1 rounded-full bg-primary/20 text-primary">Tailored</span>
                  </div>
                ))}
              </div>
            </div>
          </motion.div>
        </div>
      </section>

      {/* Features */}
      <section className="py-16 sm:py-20 border-t border-border/30">
        <div className="container max-w-5xl px-4">
          <motion.h2 className="text-2xl sm:text-3xl md:text-4xl font-bold text-center mb-4" initial="hidden" whileInView="visible" viewport={{ once: true }} variants={fadeUp} custom={0}>
            Everything You Need to <span className="gradient-text">Stand Out</span>
          </motion.h2>
          <motion.p className="text-muted-foreground text-center mb-10 sm:mb-12 max-w-xl mx-auto" initial="hidden" whileInView="visible" viewport={{ once: true }} variants={fadeUp} custom={1}>
            Three powerful AI features working together to maximize your chances.
          </motion.p>
          <div className="grid sm:grid-cols-2 md:grid-cols-3 gap-4 sm:gap-6">
            {features.map((f, i) => (
              <motion.div key={f.title} className="glass-card p-6 hover:border-primary/30 transition-colors" initial="hidden" whileInView="visible" viewport={{ once: true }} variants={fadeUp} custom={i + 2}>
                <div className="w-12 h-12 rounded-xl gradient-bg flex items-center justify-center mb-4">
                  <f.icon className="h-6 w-6 text-primary-foreground" />
                </div>
                <h3 className="text-lg font-semibold mb-2">{f.title}</h3>
                <p className="text-sm text-muted-foreground">{f.desc}</p>
              </motion.div>
            ))}
          </div>
        </div>
      </section>

      {/* How It Works */}
      <section className="py-16 sm:py-20 border-t border-border/30">
        <div className="container max-w-5xl px-4">
          <motion.h2 className="text-2xl sm:text-3xl md:text-4xl font-bold text-center mb-10 sm:mb-12" initial="hidden" whileInView="visible" viewport={{ once: true }} variants={fadeUp} custom={0}>
            How It <span className="gradient-text">Works</span>
          </motion.h2>
          <div className="grid sm:grid-cols-2 md:grid-cols-3 gap-6 sm:gap-8">
            {steps.map((s, i) => (
              <motion.div key={s.step} className="text-center" initial="hidden" whileInView="visible" viewport={{ once: true }} variants={fadeUp} custom={i + 1}>
                <div className="w-16 h-16 rounded-2xl bg-muted flex items-center justify-center mx-auto mb-4">
                  <s.icon className="h-8 w-8 text-primary" />
                </div>
                <span className="text-xs font-bold text-secondary">{s.step}</span>
                <h3 className="text-lg font-semibold mt-1 mb-2">{s.title}</h3>
                <p className="text-sm text-muted-foreground">{s.desc}</p>
              </motion.div>
            ))}
          </div>
        </div>
      </section>

      {/* Testimonials */}
      <section className="py-16 sm:py-20 border-t border-border/30">
        <div className="container max-w-5xl px-4">
          <motion.h2 className="text-2xl sm:text-3xl md:text-4xl font-bold text-center mb-10 sm:mb-12" initial="hidden" whileInView="visible" viewport={{ once: true }} variants={fadeUp} custom={0}>
            Loved by <span className="gradient-text">Job Seekers</span>
          </motion.h2>
          <div className="grid sm:grid-cols-2 md:grid-cols-3 gap-4 sm:gap-6">
            {testimonials.map((t, i) => (
              <motion.div key={t.name} className="glass-card p-6" initial="hidden" whileInView="visible" viewport={{ once: true }} variants={fadeUp} custom={i + 1}>
                <div className="flex gap-1 mb-3">
                  {Array.from({ length: t.rating }).map((_, j) => (
                    <Star key={j} className="h-4 w-4 fill-secondary text-secondary" />
                  ))}
                </div>
                <p className="text-sm text-muted-foreground mb-4">"{t.text}"</p>
                <div>
                  <div className="font-medium text-sm">{t.name}</div>
                  <div className="text-xs text-muted-foreground">{t.role}</div>
                </div>
              </motion.div>
            ))}
          </div>
        </div>
      </section>

      {/* CTA */}
      <section className="py-16 sm:py-20 border-t border-border/30">
        <div className="container max-w-2xl text-center px-4">
          <motion.h2 className="text-2xl sm:text-3xl md:text-4xl font-bold mb-4" initial="hidden" whileInView="visible" viewport={{ once: true }} variants={fadeUp} custom={0}>
            Ready to Land Your <span className="gradient-text">Dream Job</span>?
          </motion.h2>
          <motion.p className="text-muted-foreground mb-8" initial="hidden" whileInView="visible" viewport={{ once: true }} variants={fadeUp} custom={1}>
            Join thousands of job seekers using AI to stand out from the crowd.
          </motion.p>
          <motion.div initial="hidden" whileInView="visible" viewport={{ once: true }} variants={fadeUp} custom={2}>
            <Link to="/register"><Button variant="hero" size="lg">Get Started Free <ArrowRight className="ml-2" /></Button></Link>
          </motion.div>
        </div>
      </section>

      {/* Footer */}
      <footer className="py-8 border-t border-border/30">
        <div className="container text-center text-sm text-muted-foreground px-4">
          © 2026 ResuMatch. All rights reserved.
        </div>
      </footer>
    </div>
  );
}
