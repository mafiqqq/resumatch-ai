import DashboardLayout from "@/components/DashboardLayout";
import { Button } from "@/components/ui/button";
import { useState } from "react";
import { Plus, X, Save, GraduationCap } from "lucide-react";
import { toast } from "@/hooks/use-toast";
import { Tabs, TabsContent, TabsList, TabsTrigger } from "@/components/ui/tabs";

interface Experience {
  id: string;
  role: string;
  company: string;
  bullets: string[];
}

interface Education {
  id: string;
  degree: string;
  institution: string;
  year: string;
  gpa: string;
}

const initialExperiences: Experience[] = [
  {
    id: "1",
    role: "Senior Frontend Engineer",
    company: "TechCorp Inc.",
    bullets: [
      "Led migration of legacy jQuery codebase to React, improving load time by 40%",
      "Mentored 3 junior developers and established code review processes",
    ],
  },
];

const initialEducation: Education[] = [
  {
    id: "1",
    degree: "B.S. Computer Science",
    institution: "Stanford University",
    year: "2018",
    gpa: "3.8",
  },
];

export default function Profile() {
  const [summary, setSummary] = useState("Experienced software engineer with 5+ years building scalable web applications. Passionate about clean code, developer experience, and shipping fast.");
  const [skills, setSkills] = useState(["React", "TypeScript", "Node.js", "Python", "AWS", "GraphQL"]);
  const [skillInput, setSkillInput] = useState("");
  const [experiences, setExperiences] = useState<Experience[]>(initialExperiences);
  const [education, setEducation] = useState<Education[]>(initialEducation);

  const addExperience = () => {
    setExperiences([...experiences, { id: Date.now().toString(), role: "", company: "", bullets: [""] }]);
  };

  const updateExp = (id: string, field: string, value: string) => {
    setExperiences(experiences.map((e) => e.id === id ? { ...e, [field]: value } : e));
  };

  const updateBullet = (expId: string, idx: number, value: string) => {
    setExperiences(experiences.map((e) => e.id === expId ? { ...e, bullets: e.bullets.map((b, i) => i === idx ? value : b) } : e));
  };

  const addBullet = (expId: string) => {
    setExperiences(experiences.map((e) => e.id === expId ? { ...e, bullets: [...e.bullets, ""] } : e));
  };

  const removeBullet = (expId: string, idx: number) => {
    setExperiences(experiences.map((e) => e.id === expId ? { ...e, bullets: e.bullets.filter((_, i) => i !== idx) } : e));
  };

  const removeExp = (id: string) => {
    setExperiences(experiences.filter((e) => e.id !== id));
  };

  const addSkill = () => {
    if (skillInput.trim() && !skills.includes(skillInput.trim())) {
      setSkills([...skills, skillInput.trim()]);
      setSkillInput("");
    }
  };

  const addEducation = () => {
    setEducation([...education, { id: Date.now().toString(), degree: "", institution: "", year: "", gpa: "" }]);
  };

  const updateEdu = (id: string, field: string, value: string) => {
    setEducation(education.map((e) => e.id === id ? { ...e, [field]: value } : e));
  };

  const removeEdu = (id: string) => {
    setEducation(education.filter((e) => e.id !== id));
  };

  return (
    <DashboardLayout>
      <div className="max-w-3xl">
        <div className="flex items-center justify-between mb-8">
          <div>
            <h1 className="text-2xl font-bold">Master Profile</h1>
            <p className="text-muted-foreground text-sm mt-1">Build your profile once, tailor it to every job.</p>
          </div>
          <Button variant="hero" size="sm" onClick={() => toast({ title: "Profile saved!", description: "Your master profile has been updated." })}>
            <Save className="h-4 w-4 mr-1" /> Save Profile
          </Button>
        </div>

        <Tabs defaultValue="experience" className="w-full">
          <TabsList className="mb-6 bg-muted/50 border border-border/30">
            <TabsTrigger value="experience">Experience</TabsTrigger>
            <TabsTrigger value="education">Education</TabsTrigger>
            <TabsTrigger value="skills">Skills</TabsTrigger>
          </TabsList>

          <TabsContent value="experience">
            {/* Summary */}
            <div className="glass-card p-6 mb-6">
              <label className="text-sm font-semibold mb-2 block">Professional Summary</label>
              <textarea
                value={summary}
                onChange={(e) => setSummary(e.target.value)}
                rows={4}
                className="w-full bg-muted/50 rounded-xl border border-border/50 p-3 text-sm text-foreground focus:outline-none focus:ring-2 focus:ring-primary/50 resize-none"
              />
            </div>

            {/* Work Experience */}
            <div className="glass-card p-6">
              <div className="flex items-center justify-between mb-4">
                <label className="text-sm font-semibold">Work Experience</label>
                <Button variant="ghost" size="sm" onClick={addExperience}><Plus className="h-4 w-4 mr-1" /> Add</Button>
              </div>
              <div className="space-y-6">
                {experiences.map((exp) => (
                  <div key={exp.id} className="bg-muted/30 rounded-xl p-4 border border-border/30">
                    <div className="flex gap-3 mb-3">
                      <input value={exp.role} onChange={(e) => updateExp(exp.id, "role", e.target.value)} placeholder="Role" className="flex-1 bg-muted/50 rounded-lg border border-border/50 px-3 py-2 text-sm focus:outline-none focus:ring-2 focus:ring-primary/50" />
                      <input value={exp.company} onChange={(e) => updateExp(exp.id, "company", e.target.value)} placeholder="Company" className="flex-1 bg-muted/50 rounded-lg border border-border/50 px-3 py-2 text-sm focus:outline-none focus:ring-2 focus:ring-primary/50" />
                      <button onClick={() => removeExp(exp.id)} className="p-2 rounded-lg hover:bg-destructive/10 text-muted-foreground hover:text-destructive transition-colors">
                        <X className="h-4 w-4" />
                      </button>
                    </div>
                    <div className="space-y-2">
                      {exp.bullets.map((bullet, idx) => (
                        <div key={idx} className="flex gap-2">
                          <span className="text-muted-foreground text-sm mt-2">•</span>
                          <input value={bullet} onChange={(e) => updateBullet(exp.id, idx, e.target.value)} placeholder="Describe an achievement…" className="flex-1 bg-muted/50 rounded-lg border border-border/50 px-3 py-2 text-sm focus:outline-none focus:ring-2 focus:ring-primary/50" />
                          <button onClick={() => removeBullet(exp.id, idx)} className="p-2 rounded-lg hover:bg-destructive/10 text-muted-foreground hover:text-destructive transition-colors">
                            <X className="h-3 w-3" />
                          </button>
                        </div>
                      ))}
                      <Button variant="ghost" size="sm" onClick={() => addBullet(exp.id)} className="text-xs"><Plus className="h-3 w-3 mr-1" /> Add Bullet</Button>
                    </div>
                  </div>
                ))}
              </div>
            </div>
          </TabsContent>

          <TabsContent value="education">
            <div className="glass-card p-6">
              <div className="flex items-center justify-between mb-4">
                <label className="text-sm font-semibold">Education</label>
                <Button variant="ghost" size="sm" onClick={addEducation}><Plus className="h-4 w-4 mr-1" /> Add</Button>
              </div>
              <div className="space-y-4">
                {education.length === 0 && (
                  <div className="text-center py-8 text-muted-foreground">
                    <GraduationCap className="h-10 w-10 mx-auto mb-3 opacity-40" />
                    <p className="text-sm">No education entries yet. Click "Add" to get started.</p>
                  </div>
                )}
                {education.map((edu) => (
                  <div key={edu.id} className="bg-muted/30 rounded-xl p-4 border border-border/30">
                    <div className="flex gap-3 mb-3">
                      <input value={edu.degree} onChange={(e) => updateEdu(edu.id, "degree", e.target.value)} placeholder="Degree (e.g. B.S. Computer Science)" className="flex-1 bg-muted/50 rounded-lg border border-border/50 px-3 py-2 text-sm focus:outline-none focus:ring-2 focus:ring-primary/50" />
                      <button onClick={() => removeEdu(edu.id)} className="p-2 rounded-lg hover:bg-destructive/10 text-muted-foreground hover:text-destructive transition-colors">
                        <X className="h-4 w-4" />
                      </button>
                    </div>
                    <div className="grid grid-cols-1 md:grid-cols-3 gap-3">
                      <input value={edu.institution} onChange={(e) => updateEdu(edu.id, "institution", e.target.value)} placeholder="Institution" className="bg-muted/50 rounded-lg border border-border/50 px-3 py-2 text-sm focus:outline-none focus:ring-2 focus:ring-primary/50" />
                      <input value={edu.year} onChange={(e) => updateEdu(edu.id, "year", e.target.value)} placeholder="Year" className="bg-muted/50 rounded-lg border border-border/50 px-3 py-2 text-sm focus:outline-none focus:ring-2 focus:ring-primary/50" />
                      <input value={edu.gpa} onChange={(e) => updateEdu(edu.id, "gpa", e.target.value)} placeholder="GPA (optional)" className="bg-muted/50 rounded-lg border border-border/50 px-3 py-2 text-sm focus:outline-none focus:ring-2 focus:ring-primary/50" />
                    </div>
                  </div>
                ))}
              </div>
            </div>
          </TabsContent>

          <TabsContent value="skills">
            <div className="glass-card p-6">
              <label className="text-sm font-semibold mb-3 block">Skills</label>
              <div className="flex flex-wrap gap-2 mb-3">
                {skills.map((s) => (
                  <span key={s} className="inline-flex items-center gap-1 px-3 py-1 rounded-full text-xs font-medium bg-primary/15 text-primary">
                    {s}
                    <button onClick={() => setSkills(skills.filter((sk) => sk !== s))} className="hover:text-destructive"><X className="h-3 w-3" /></button>
                  </span>
                ))}
              </div>
              <div className="flex gap-2">
                <input value={skillInput} onChange={(e) => setSkillInput(e.target.value)} onKeyDown={(e) => e.key === "Enter" && addSkill()} placeholder="Add a skill…" className="flex-1 bg-muted/50 rounded-lg border border-border/50 px-3 py-2 text-sm focus:outline-none focus:ring-2 focus:ring-primary/50" />
                <Button variant="outline" size="sm" onClick={addSkill}>Add</Button>
              </div>
            </div>
          </TabsContent>
        </Tabs>
      </div>
    </DashboardLayout>
  );
}
