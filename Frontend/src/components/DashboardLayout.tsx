import { Link, useLocation, useNavigate } from "react-router-dom";
import { LayoutDashboard, User, PlusCircle, FileText, BarChart3, Menu, LogOut } from "lucide-react";
import { cn } from "@/lib/utils";
import { useState } from "react";
import { useAuth } from "@/context/AuthContext";

const navItems = [
  { title: "Dashboard", path: "/dashboard", icon: LayoutDashboard },
  { title: "Profile", path: "/profile", icon: User },
  { title: "New Application", path: "/apply", icon: PlusCircle },
  { title: "Results", path: "/results", icon: FileText },
  { title: "Analytics", path: "/analytics", icon: BarChart3 },
];

export default function DashboardLayout({ children }: { children: React.ReactNode }) {
  const location = useLocation();
  const navigate = useNavigate();
  const { logout } = useAuth();
  const [collapsed, setCollapsed] = useState(false);

  const handleLogout = () => {
    logout();
    navigate("/login");
  };

  return (
    <div className="min-h-screen flex bg-background">
      {/* Sidebar */}
      <aside className={cn(
        "border-r border-border/50 bg-card/40 backdrop-blur-xl flex flex-col transition-all duration-300",
        collapsed ? "w-16" : "w-60"
      )}>
        <div className="h-16 flex items-center px-4 border-b border-border/50">
          {!collapsed && <Link to="/" className="text-lg font-bold gradient-text">ResuMatch</Link>}
          <button onClick={() => setCollapsed(!collapsed)} className={cn("p-2 rounded-lg hover:bg-muted transition-colors", collapsed && "mx-auto")}>
            <Menu className="h-4 w-4 text-muted-foreground" />
          </button>
        </div>
        <nav className="flex-1 p-3 space-y-1">
          {navItems.map((item) => {
            const active = location.pathname === item.path;
            return (
              <Link key={item.path} to={item.path} className={cn(
                "flex items-center gap-3 px-3 py-2.5 rounded-xl text-sm font-medium transition-all",
                active ? "bg-primary/15 text-primary" : "text-muted-foreground hover:bg-muted hover:text-foreground"
              )}>
                <item.icon className="h-5 w-5 shrink-0" />
                {!collapsed && <span>{item.title}</span>}
              </Link>
            );
          })}
        </nav>
        <div className="p-3 border-t border-border/50 space-y-1">
          <button
            onClick={handleLogout}
            className={cn(
              "flex items-center gap-3 px-3 py-2.5 rounded-xl text-sm font-medium transition-all w-full text-muted-foreground hover:bg-destructive/10 hover:text-destructive",
              collapsed && "justify-center"
            )}
          >
            <LogOut className="h-5 w-5 shrink-0" />
            {!collapsed && <span>Logout</span>}
          </button>
        </div>
      </aside>

      {/* Main */}
      <main className="flex-1 overflow-auto">
        <div className="p-6 md:p-8">{children}</div>
      </main>
    </div>
  );
}
