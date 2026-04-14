import DashboardLayout from "@/components/DashboardLayout";
import { motion } from "framer-motion";
import { Sankey, Tooltip, Layer, Rectangle } from "recharts";

const sankeyData = {
  nodes: [
    { name: "Applications Sent" },      // 0
    { name: "Resume Viewed" },           // 1
    { name: "No Response" },             // 2
    { name: "Phone Screen" },            // 3
    { name: "Rejected (Screen)" },       // 4
    { name: "Technical Interview" },     // 5
    { name: "Rejected (Technical)" },    // 6
    { name: "Final Round" },             // 7
    { name: "Offer Received" },          // 8
    { name: "Offer Declined" },          // 9
    { name: "Accepted" },               // 10
  ],
  links: [
    { source: 0, target: 1, value: 42 },
    { source: 0, target: 2, value: 18 },
    { source: 1, target: 3, value: 28 },
    { source: 1, target: 2, value: 14 },
    { source: 3, target: 5, value: 18 },
    { source: 3, target: 4, value: 10 },
    { source: 5, target: 7, value: 12 },
    { source: 5, target: 6, value: 6 },
    { source: 7, target: 8, value: 8 },
    { source: 7, target: 6, value: 4 },
    { source: 8, target: 10, value: 5 },
    { source: 8, target: 9, value: 3 },
  ],
};

const nodeColors = [
  "hsl(239, 84%, 67%)",  // primary - Applications Sent
  "hsl(199, 89%, 48%)",  // secondary - Resume Viewed
  "hsl(0, 0%, 40%)",     // muted - No Response
  "hsl(199, 89%, 48%)",  // secondary - Phone Screen
  "hsl(0, 72%, 51%)",    // red - Rejected Screen
  "hsl(239, 84%, 67%)",  // primary - Technical
  "hsl(0, 72%, 51%)",    // red - Rejected Technical
  "hsl(199, 89%, 48%)",  // secondary - Final Round
  "hsl(160, 84%, 39%)",  // green - Offer
  "hsl(45, 93%, 47%)",   // amber - Declined
  "hsl(160, 84%, 39%)",  // green - Accepted
];

function SankeyNode({ x, y, width, height, index, payload }: any) {
  const color = nodeColors[index] || "hsl(239, 84%, 67%)";
  return (
    <Layer key={`node-${index}`}>
      <Rectangle
        x={x}
        y={y}
        width={width}
        height={height}
        fill={color}
        fillOpacity={0.9}
        rx={4}
        ry={4}
      />
      <text
        x={x + width + 8}
        y={y + height / 2}
        textAnchor="start"
        dominantBaseline="central"
        className="fill-foreground text-xs font-medium"
      >
        {payload.name}
      </text>
      <text
        x={x + width + 8}
        y={y + height / 2 + 14}
        textAnchor="start"
        dominantBaseline="central"
        className="fill-muted-foreground text-[10px]"
      >
        {payload.value}
      </text>
    </Layer>
  );
}

function SankeyLink({ sourceX, targetX, sourceY, targetY, sourceControlX, targetControlX, linkWidth, index }: any) {
  const gradientId = `link-gradient-${index}`;
  const sourceNode = sankeyData.links[index]?.source ?? 0;
  const targetNode = sankeyData.links[index]?.target ?? 0;
  const sourceColor = nodeColors[sourceNode] || "hsl(239, 84%, 67%)";
  const targetColor = nodeColors[targetNode] || "hsl(239, 84%, 67%)";

  return (
    <Layer key={`link-${index}`}>
      <defs>
        <linearGradient id={gradientId} x1="0%" y1="0%" x2="100%" y2="0%">
          <stop offset="0%" stopColor={sourceColor} stopOpacity={0.4} />
          <stop offset="100%" stopColor={targetColor} stopOpacity={0.2} />
        </linearGradient>
      </defs>
      <path
        d={`
          M${sourceX},${sourceY + linkWidth / 2}
          C${sourceControlX},${sourceY + linkWidth / 2}
            ${targetControlX},${targetY + linkWidth / 2}
            ${targetX},${targetY + linkWidth / 2}
          L${targetX},${targetY - linkWidth / 2}
          C${targetControlX},${targetY - linkWidth / 2}
            ${sourceControlX},${sourceY - linkWidth / 2}
            ${sourceX},${sourceY - linkWidth / 2}
          Z
        `}
        fill={`url(#${gradientId})`}
        strokeWidth={0}
      />
    </Layer>
  );
}

export default function Analytics() {
  return (
    <DashboardLayout>
      <div className="max-w-6xl">
        <div className="mb-8">
          <h1 className="text-2xl font-bold">Analytics</h1>
          <p className="text-muted-foreground text-sm mt-1">
            Visualize your application pipeline and conversion rates.
          </p>
        </div>

        <motion.div
          className="glass-card p-6"
          initial={{ opacity: 0, y: 20 }}
          animate={{ opacity: 1, y: 0 }}
        >
          <h2 className="text-lg font-semibold mb-1">Application Flow</h2>
          <p className="text-muted-foreground text-xs mb-6">
            Track how your applications progress through each stage.
          </p>
          <div className="w-full overflow-x-auto">
            <Sankey
              width={900}
              height={450}
              data={sankeyData}
              node={<SankeyNode />}
              link={<SankeyLink />}
              nodePadding={30}
              nodeWidth={12}
              margin={{ top: 20, right: 160, bottom: 20, left: 20 }}
            >
              <Tooltip />
            </Sankey>
          </div>
        </motion.div>
      </div>
    </DashboardLayout>
  );
}
