import { useQuery } from '@tanstack/react-query';
import { assignmentApi } from '../api/endpoints';
import AssignmentCard from '../components/AssignmentCard';
import { ErrorBox } from '../components/ui';

export default function WorkerAssignmentsPage() {
  const assignments = useQuery({ queryKey: ['my-assignments'], queryFn: assignmentApi.mine });

  return (
    <>
      <div className="page-head">
        <h1>İşlerim</h1>
        <button className="secondary small" onClick={() => assignments.refetch()}>
          Yenile
        </button>
      </div>
      <ErrorBox error={assignments.error} />
      {assignments.data?.length === 0 && <p className="muted">Henüz bir başvurunuz yok.</p>}
      <div className="stack">
        {assignments.data?.map((a) => (
          <AssignmentCard key={a.id} assignment={a} viewer="Worker" onChanged={() => assignments.refetch()} />
        ))}
      </div>
    </>
  );
}
