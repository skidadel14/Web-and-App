import React, { useEffect, useState } from 'react';
import apiClient from '../../api/apiClient';

interface Section {
  sectionId: number;
  courseCode: string;
  courseName: string;
  instructorName: string;
  scheduleJson: string;
  isEnrolled: boolean;
}

interface ParsedSchedule {
  dayOfWeek: number; // 0 = Sunday, 1 = Monday, etc.
  startTime: string;
  endTime: string;
  courseCode: string;
  courseName: string;
  instructorName: string;
}

const DAYS = ['Sunday', 'Monday', 'Tuesday', 'Wednesday', 'Thursday', 'Friday', 'Saturday'];

export const StudentSchedule: React.FC = () => {
  const [scheduleItems, setScheduleItems] = useState<ParsedSchedule[]>([]);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState<string | null>(null);

  useEffect(() => {
    // Semester 1 is the seeded semester
    apiClient.get<Section[]>('/sections?semesterId=1')
      .then((res) => {
        const enrolledSections = res.data.filter(s => s.isEnrolled);
        const items: ParsedSchedule[] = [];

        enrolledSections.forEach((sec) => {
          try {
            const rawItems = JSON.parse(sec.scheduleJson);
            if (Array.isArray(rawItems)) {
              rawItems.forEach((raw) => {
                items.push({
                  dayOfWeek: raw.dayOfWeek ?? raw.DayOfWeek,
                  startTime: raw.startTime ?? raw.StartTime,
                  endTime: raw.endTime ?? raw.EndTime,
                  courseCode: sec.courseCode,
                  courseName: sec.courseName,
                  instructorName: sec.instructorName
                });
              });
            }
          } catch (e) {
            console.error('Failed to parse schedule JSON for section', sec.sectionId, e);
          }
        });

        // Sort items by day and start time
        items.sort((a, b) => {
          if (a.dayOfWeek !== b.dayOfWeek) return a.dayOfWeek - b.dayOfWeek;
          return a.startTime.localeCompare(b.startTime);
        });

        setScheduleItems(items);
      })
      .catch((err) => {
        console.error(err);
        setError('Unable to load class schedule. Please make sure registration is open and you are enrolled.');
      })
      .finally(() => {
        setLoading(false);
      });
  }, []);

  if (loading) {
    return <div className="brand-subtitle">Loading schedule...</div>;
  }

  return (
    <div style={{ display: 'flex', flexDirection: 'column', gap: '24px' }}>
      <div className="glass-panel" style={{ padding: '32px' }}>
        <h1 style={{ marginBottom: '8px' }}>Weekly Schedule</h1>
        <p style={{ color: 'var(--text-muted)' }}>Your weekly class timetable and lecture schedules.</p>
      </div>

      {error ? (
        <div className="glass-panel" style={{ padding: '24px', color: 'var(--text-muted)', textAlign: 'center' }}>
          {error}
        </div>
      ) : scheduleItems.length === 0 ? (
        <div className="glass-panel" style={{ padding: '40px', textAlign: 'center' }}>
          <p style={{ color: 'var(--text-muted)' }}>You have no enrolled classes scheduled for this semester.</p>
        </div>
      ) : (
        <div style={{ display: 'grid', gridTemplateColumns: 'repeat(auto-fit, minmax(300px, 1fr))', gap: '24px' }}>
          {DAYS.map((dayName, dayIndex) => {
            const dayLectures = scheduleItems.filter(item => item.dayOfWeek === dayIndex);
            if (dayLectures.length === 0) return null;

            return (
              <div key={dayName} className="glass-panel" style={{ padding: '24px' }}>
                <h3 style={{ borderBottom: '1px solid var(--border-color)', paddingBottom: '12px', marginBottom: '16px', color: 'var(--accent)' }}>
                  {dayName}
                </h3>
                <div style={{ display: 'flex', flexDirection: 'column', gap: '12px' }}>
                  {dayLectures.map((lecture, idx) => (
                    <div key={idx} style={{
                      padding: '16px',
                      background: 'rgba(255,255,255,0.03)',
                      borderLeft: '4px solid var(--primary)',
                      borderRadius: '4px'
                    }}>
                      <div style={{ fontWeight: 'bold', fontSize: '1.05rem' }}>{lecture.courseCode}</div>
                      <div style={{ fontSize: '0.9rem', color: 'var(--text-main)', margin: '4px 0' }}>{lecture.courseName}</div>
                      <div style={{ fontSize: '0.8rem', color: 'var(--text-muted)' }}>👤 {lecture.instructorName}</div>
                      <div style={{ fontSize: '0.8rem', color: 'var(--accent)', marginTop: '8px', fontWeight: 'bold' }}>
                        ⏱️ {lecture.startTime.slice(0, 5)} - {lecture.endTime.slice(0, 5)}
                      </div>
                    </div>
                  ))}
                </div>
              </div>
            );
          })}
        </div>
      )}
    </div>
  );
};
