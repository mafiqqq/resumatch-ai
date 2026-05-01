import DashboardLayout from "@/components/DashboardLayout";
import { useEffect, useState } from "react";
import { Tabs, TabsContent, TabsList, TabsTrigger } from "@/components/ui/tabs";
import { Skeleton } from "@/components/ui/skeleton";
import { profileService, type UserProfileDto } from "@/services/profileService";
import SummarySection from "@/components/profile/SummarySection";
import ExperienceSection from "@/components/profile/ExperienceSection";
import EducationSection from "@/components/profile/EducationSection";
import SkillsSection from "@/components/profile/SkillsSection";
import BasicInfoSection from "@/components/profile/BasicInfoSection";

export default function Profile() {
  const [profile, setProfile] = useState<UserProfileDto | null>(null);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState<string | null>(null);

  const loadProfile = async () => {
    setLoading(true);
    setError(null);
    try {
      const data = await profileService.getProfile();
      setProfile(data);
    } catch (e: any) {
      setError(e.message);
    } finally {
      setLoading(false);
    }
  };

  useEffect(() => {
    loadProfile();
  }, []);

  if (loading) {
    return (
      <DashboardLayout>
        <div className="max-w-3xl space-y-6">
          <Skeleton className="h-8 w-48" />
          <Skeleton className="h-4 w-64" />
          <Skeleton className="h-40 w-full rounded-xl" />
          <Skeleton className="h-40 w-full rounded-xl" />
        </div>
      </DashboardLayout>
    );
  }

  if (error || !profile) {
    return (
      <DashboardLayout>
        <div className="max-w-3xl text-center py-20">
          <p className="text-destructive mb-2">Failed to load profile</p>
          <p className="text-muted-foreground text-sm">{error}</p>
        </div>
      </DashboardLayout>
    );
  }

  return (
    <DashboardLayout>
      <div className="max-w-3xl">
        <div className="mb-8">
          <h1 className="text-2xl font-bold">Master Profile</h1>
          <p className="text-muted-foreground text-sm mt-1">Build your profile once, tailor it to every job.</p>
        </div>

        <div className="mb-6">
          <BasicInfoSection
            initialFullName={profile.fullName ?? ""}
            initialEmail={profile.email ?? ""}
            initialPhone={profile.phone ?? ""}
          />
        </div>

        <Tabs defaultValue="experience" className="w-full">
          <TabsList className="mb-6 bg-muted/50 border border-border/30">
            <TabsTrigger value="experience">Experience</TabsTrigger>
            <TabsTrigger value="education">Education</TabsTrigger>
            <TabsTrigger value="skills">Skills</TabsTrigger>
          </TabsList>

          <TabsContent value="experience" className="space-y-6">
            <SummarySection profileId={profile.id} initialSummary={profile.summary} />
            <ExperienceSection initialExperiences={profile.workExperiences} onRefresh={loadProfile} />
          </TabsContent>

          <TabsContent value="education">
            <EducationSection initialEducation={profile.educations} onRefresh={loadProfile} />
          </TabsContent>

          <TabsContent value="skills">
            <SkillsSection initialSkills={profile.skills} />
          </TabsContent>
        </Tabs>
      </div>
    </DashboardLayout>
  );
}
