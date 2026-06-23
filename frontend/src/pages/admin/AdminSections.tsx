import React, { useEffect, useState } from 'react';
import apiClient from '../../api/apiClient';

interface Section {
  id: string;
  courseId: string;
  instructorId: string;
  semesterId: string;
  scheduleJson: string;
  capacity: number;
}

interface Course {
  id: string;
  code: string;
  name: string;
}

interface Instructor {
  id: string;
  fullName: string;
}

interface Semester {
  id: string;
  name: string;
  isCurrent: boolean;
}

export const AdminSections: React.FC = () => {
  const [sections, setSections] = useState<Section[]>([]);
  const [courses, setCourses] = useState<Course[]>([]);
  const [instructors, setInstructors] = useState<Instructor[]>([]);
  const [semesters, setSemesters] = useState<Semester[]>([]);
  const [loading, setLoading] = useState(true);

  // Form State
  const [editingSection, setEditingSection] = useState<Section | null>(null);
  const [isNew, setIsNew] = useState(false);
  const [courseId, setCourseId] = useState<string | ''>('');
  const [instructorId, setInstructorId] = useState<string | ''>('');
  const [semesterId, setSemesterId] = useState<string>('');
  const [capacity, setCapacity] = useState<number>(30);
  const [scheduleJson, setScheduleJson] = useState('[]');

  const loadData = async () => {
    setLoading(true);
    try {
      const [secRes, courseRes, instRes, semRes] = await Promise.all([
        apiClient.get<Section[]>('/sections'),
        apiClient.get<Course[]>('/courses'),
        apiClient.get<Instructor[]>('/instructors'),
        apiClient.get<Semester[]>('/semesters'),
      ]);
      setSections(secRes.data);
      setCourses(courseRes.data);
      setInstructors(instRes.data);
      setSemesters(semRes.data);
      // Default to current semester
      const current = semRes.data.find(s => s.isCurrent) ?? semRes.data[0];
      if (current) setSemesterId(current.id);
    } catch (err) {
      console.error('Failed to load sections data', err);
    } finally {
      setLoading(false);
    }
  };

  useEffect(() => {
    loadData();
  }, []);

  const openNewForm = () => {
    setIsNew(true);
    setEditingSection({
      id: '',
      courseId: courses[0]?.id || '',
      instructorId: instructors[0]?.id || '',
      semesterId: semesters.find(s => s.isCurrent)?.id ?? semesters[0]?.id ?? '',
      capacity: 30,
      scheduleJson: '[]'
    });
    setCourseId(courses[0]?.id || '');
    setInstructorId(instructors[0]?.id || '');
    const defaultSem = semesters.find(s => s.isCurrent) ?? semesters[0];
    if (defaultSem) setSemesterId(defaultSem.id);
    setCapacity(30);
    setScheduleJson('[]');
  };

  const openEditForm = (sec: Section) => {
    setIsNew(false);
    setEditingSection(sec);
    setCourseId(sec.courseId);
    setInstructorId(sec.instructorId);
    setSemesterId(sec.semesterId);
    setCapacity(sec.capacity);
    setScheduleJson(sec.scheduleJson);
  };

  const handleSave = (e: React.FormEvent) => {
    e.preventDefault();
    if (!editingSection || courseId === '' || instructorId === '') return;

    const payload = {
      id: editingSection.id,
      courseId,
      instructorId,
      semesterId,
      capacity,
      scheduleJson,
    };

    const request = isNew
      ? apiClient.post('/sections', payload)
      : apiClient.put(`/sections/${editingSection.id}`, payload);

    request
      .then(() => {
        alert(isNew ? 'Section created successfully!' : 'Section updated successfully!');
        setEditingSection(null);
        loadData();
      })
      .catch((err) => {
        alert(err.response?.data?.message || 'Failed to save section.');
      });
  };

  const handleDelete = (id: string) => {
    if (!window.confirm('Are you sure you want to soft-delete this section? Historical records will remain intact.')) return;
    apiClient.delete(`/sections/${id}`)
      .then(() => {
        alert('Section soft-deleted successfully.');
        loadData();
      })
      .catch((err) => {
        alert(err.response?.data?.message || 'Failed to soft-delete section.');
      });
  };

  const getCourseInfo = (id: number) => {
    const course = courses.find(c => c.id === id);
    return course ? `${course.code} - ${course.name}` : `Course ${id}`;
  };

  const getInstructorName = (id: number) => {
    const inst = instructors.find(i => i.id === id);
    return inst ? inst.fullName : `Instructor ${id}`;
  };

  const formatSchedule = (json: string) => {
    try {
      const items = JSON.parse(json);
      if (Array.isArray(items)) {
        const days = ['Sun', 'Mon', 'Tue', 'Wed', 'Thu', 'Fri', 'Sat'];
        return items.map((it: any) => {
          const day = days[it.dayOfWeek ?? it.DayOfWeek] || 'Day';
          const start = (it.startTime ?? it.StartTime).slice(0, 5);
          const end = (it.endTime ?? it.EndTime).slice(0, 5);
          return `${day} ${start}-${end}`;
        }).join(', ');
      }
    } catch {
      return 'None';
    }
    return 'None';
  };

  if (loading && sections.length === 0) {
    return <div className="brand-subtitle">Loading section logs...</div>;
  }

  return (
    <div style={{ display: 'flex', flexDirection: 'column', gap: '24px' }}>
      <div className="glass-panel" style={{ padding: '32px', display: 'flex', justifyContent: 'space-between', alignItems: 'center', flexWrap: 'wrap', gap: '16px' }}>
        <div>
          <h1 style={{ marginBottom: '8px' }}>Sections Management</h1>
          <p style={{ color: 'var(--text-muted)' }}>Configure schedule lists, capacities, and teacher allocations.</p>
        </div>
        <button className="glass-btn primary" onClick={openNewForm}>
          ➕ Create Section
        </button>
      </div>

      <div className="glass-panel" style={{ padding: '24px', overflowX: 'auto' }}>
        <table style={{ width: '100%', borderCollapse: 'collapse', textAlign: 'left' }}>
          <thead>
            <tr style={{ borderBottom: '1px solid var(--border-color)', color: 'var(--text-muted)', fontSize: '0.9rem' }}>
              <th style={{ padding: '16px 12px' }}>ID</th>
              <th style={{ padding: '16px 12px' }}>Course</th>
              <th style={{ padding: '16px 12px' }}>Instructor</th>
              <th style={{ padding: '16px 12px' }}>Schedule</th>
              <th style={{ padding: '16px 12px' }}>Capacity</th>
              <th style={{ padding: '16px 12px', textAlign: 'right' }}>Actions</th>
            </tr>
          </thead>
          <tbody>
            {sections.map((sec) => (
              <tr key={sec.id} style={{ borderBottom: '1px solid rgba(255,255,255,0.05)' }}>
                <td style={{ padding: '16px 12px' }}>{sec.id}</td>
                <td style={{ padding: '16px 12px', fontWeight: 'bold' }}>{getCourseInfo(sec.courseId)}</td>
                <td style={{ padding: '16px 12px' }}>{getInstructorName(sec.instructorId)}</td>
                <td style={{ padding: '16px 12px', fontSize: '0.9rem' }}>{formatSchedule(sec.scheduleJson)}</td>
                <td style={{ padding: '16px 12px' }}>{sec.capacity} Seats</td>
                <td style={{ padding: '16px 12px', textAlign: 'right' }}>
                  <div style={{ display: 'flex', gap: '8px', justifyContent: 'flex-end' }}>
                    <button className="glass-btn" style={{ padding: '6px 12px', fontSize: '0.85rem' }} onClick={() => openEditForm(sec)}>
                      ✏️ Edit
                    </button>
                    <button className="glass-btn" style={{ padding: '6px 12px', fontSize: '0.85rem', borderColor: 'var(--error)', color: 'var(--error)' }} onClick={() => handleDelete(sec.id)}>
                      🗑️ Delete
                    </button>
                  </div>
                </td>
              </tr>
            ))}
          </tbody>
        </table>
      </div>

      {editingSection && (
        <div style={{
          position: 'fixed',
          top: 0,
          left: 0,
          right: 0,
          bottom: 0,
          background: 'rgba(0,0,0,0.8)',
          zIndex: 1000,
          display: 'flex',
          justifyContent: 'center',
          alignItems: 'center',
          padding: '20px'
        }}>
          <div className="glass-panel" style={{ width: '100%', maxWidth: '500px', padding: '32px', background: '#1e293b' }}>
            <h2 style={{ marginBottom: '16px' }}>{isNew ? 'Create Section' : 'Edit Section'}</h2>
            <form onSubmit={handleSave} style={{ display: 'flex', flexDirection: 'column', gap: '16px' }}>
              <div className="form-group">
                <label className="form-label">Course</label>
                <select
                  className="form-input"
                  style={{ background: 'rgba(15,23,42,0.9)' }}
                  required
                  value={courseId}
                  onChange={(e) => setCourseId(e.target.value)}
                >
                  {courses.map(c => <option key={c.id} value={c.id}>{c.code} - {c.name}</option>)}
                </select>
              </div>

              <div className="form-group">
                <label className="form-label">Instructor</label>
                <select
                  className="form-input"
                  style={{ background: 'rgba(15,23,42,0.9)' }}
                  required
                  value={instructorId}
                  onChange={(e) => setInstructorId(e.target.value)}
                >
                  {instructors.map(i => <option key={i.id} value={i.id}>{i.fullName}</option>)}
                </select>
              </div>

              <div style={{ display: 'grid', gridTemplateColumns: '1fr 1fr', gap: '16px' }}>
                <div className="form-group">
                  <label className="form-label">Semester</label>
                  <select
                    className="form-input"
                    style={{ background: 'rgba(15,23,42,0.9)' }}
                    required
                    value={semesterId}
                    onChange={(e) => setSemesterId(e.target.value)}
                  >
                    {semesters.map(s => (
                      <option key={s.id} value={s.id}>
                        {s.name}{s.isCurrent ? ' (Current)' : ''}
                      </option>
                    ))}
                  </select>
                </div>
                <div className="form-group">
                  <label className="form-label">Capacity</label>
                  <input
                    type="number"
                    className="form-input"
                    required
                    value={capacity}
                    onChange={(e) => setCapacity(Number(e.target.value))}
                  />
                </div>
              </div>

              <div className="form-group">
                <label className="form-label">Schedule JSON</label>
                <textarea
                  className="form-input"
                  style={{ minHeight: '80px', fontFamily: 'monospace' }}
                  required
                  value={scheduleJson}
                  onChange={(e) => setScheduleJson(e.target.value)}
                />
                <span style={{ fontSize: '0.75rem', color: 'var(--text-muted)' }}>
                  Format: {'[{"DayOfWeek": 1, "StartTime": "08:30:00", "EndTime": "10:00:00"}]'}
                </span>
              </div>

              <div style={{ display: 'flex', gap: '16px', marginTop: '16px' }}>
                <button
                  type="button"
                  className="glass-btn"
                  style={{ flex: 1, justifyContent: 'center' }}
                  onClick={() => setEditingSection(null)}
                >
                  Cancel
                </button>
                <button
                  type="submit"
                  className="glass-btn primary"
                  style={{ flex: 1, justifyContent: 'center' }}
                >
                  Save Section
                </button>
              </div>
            </form>
          </div>
        </div>
      )}
    </div>
  );
};
