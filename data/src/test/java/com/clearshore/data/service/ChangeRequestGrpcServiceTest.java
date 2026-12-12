package com.clearshore.data.service;

import com.clearshore.data.entity.ChangeRequest;
import com.clearshore.data.entity.ChangeStatus;
import com.clearshore.data.entity.ChangeTarget;
import com.clearshore.data.entity.ChangeType;
import com.clearshore.data.generated.ChangeRequestProto;
import com.clearshore.data.repository.ChangeRequestRepository;
import com.google.protobuf.Empty;
import io.grpc.Status;
import org.junit.jupiter.api.Test;
import org.springframework.dao.DataIntegrityViolationException;

import java.sql.SQLException;
import java.util.List;
import java.util.Optional;

import static org.junit.jupiter.api.Assertions.assertEquals;
import static org.junit.jupiter.api.Assertions.assertNull;
import static org.junit.jupiter.api.Assertions.assertTrue;
import static org.mockito.ArgumentMatchers.any;
import static org.mockito.Mockito.mock;
import static org.mockito.Mockito.never;
import static org.mockito.Mockito.verify;
import static org.mockito.Mockito.when;

class ChangeRequestGrpcServiceTest {

  private final ChangeRequestRepository repo = mock(ChangeRequestRepository.class);
  private final ChangeRequestGrpcService service = new ChangeRequestGrpcService(repo);

  private static ChangeRequest pending() {
    return new ChangeRequest(ChangeTarget.MEDIA, ChangeType.UPDATE, 5, "{}", 1, ChangeStatus.PENDING);
  }

  private static ChangeRequestProto.ChangeRequestId id(int id) {
    return ChangeRequestProto.ChangeRequestId.newBuilder().setId(id).build();
  }

  // Helper: a valid Create message for an update of media item 5.
  private static ChangeRequestProto.ChangeRequest createMessage() {
    return ChangeRequestProto.ChangeRequest.newBuilder()
        .setTargetType(ChangeRequestProto.ChangeTarget.CHANGE_TARGET_MEDIA)
        .setType(ChangeRequestProto.ChangeType.CHANGE_TYPE_UPDATE)
        .setTargetId(5)
        .setPayloadJson("{}")
        .setStatus(ChangeRequestProto.ChangeStatus.CHANGE_STATUS_PENDING)
        .setRequestedBy(1)
        .build();
  }

  @Test
  void getManyWithNoFiltersPassesNulls() {
    when(repo.findFiltered(null, null, null, null)).thenReturn(List.of(pending()));
    Recorder<ChangeRequestProto.ChangeRequestList> out = new Recorder<>();

    service.getMany(ChangeRequestProto.GetManyChangeRequestsRequest.getDefaultInstance(), out);

    assertNull(out.error);
    assertEquals(1, out.value.getItemsCount());
  }

  @Test
  void getManyPassesTheFilters() {
    service.getMany(ChangeRequestProto.GetManyChangeRequestsRequest.newBuilder()
        .setTargetType(ChangeRequestProto.ChangeTarget.CHANGE_TARGET_MEDIA)
        .setTargetId(5)
        .setStatus(ChangeRequestProto.ChangeStatus.CHANGE_STATUS_PENDING)
        .build(), new Recorder<>());

    verify(repo).findFiltered(ChangeTarget.MEDIA, 5, ChangeStatus.PENDING, null);
  }

  @Test
  void getSingleReturnsTheRequest() {
    when(repo.findById(1)).thenReturn(Optional.of(pending()));
    Recorder<ChangeRequestProto.ChangeRequest> out = new Recorder<>();

    service.getSingle(id(1), out);

    assertEquals(ChangeRequestProto.ChangeTarget.CHANGE_TARGET_MEDIA, out.value.getTargetType());
    assertEquals(5, out.value.getTargetId());
  }

  @Test
  void getSingleNotFound() {
    when(repo.findById(9)).thenReturn(Optional.empty());
    Recorder<ChangeRequestProto.ChangeRequest> out = new Recorder<>();

    service.getSingle(id(9), out);

    assertEquals(Status.Code.NOT_FOUND, out.code());
  }

  // Two requests for one item at the same moment: the unique index rejects the second one.
  @Test
  void createReportsTheUniqueIndexConflictAsAlreadyExists() {
    when(repo.save(any())).thenThrow(new DataIntegrityViolationException("duplicate",
        new SQLException("duplicate key value violates unique constraint", "23505")));
    Recorder<ChangeRequestProto.ChangeRequest> out = new Recorder<>();

    service.create(createMessage(), out);

    assertEquals(Status.Code.ALREADY_EXISTS, out.code());
  }

  // Any other integrity error (check constraint, not null...) is still bad data, not a conflict.
  @Test
  void createKeepsOtherIntegrityErrorsAsInvalidArgument() {
    when(repo.save(any())).thenThrow(new DataIntegrityViolationException("bad",
        new SQLException("check constraint", "23514")));
    Recorder<ChangeRequestProto.ChangeRequest> out = new Recorder<>();

    service.create(createMessage(), out);

    assertEquals(Status.Code.INVALID_ARGUMENT, out.code());
  }

  @Test
  void updateStatusSavesTheNewStatus() {
    when(repo.findById(1)).thenReturn(Optional.of(pending()));
    when(repo.save(any())).thenAnswer(i -> i.getArgument(0));
    Recorder<ChangeRequestProto.ChangeRequest> out = new Recorder<>();

    service.updateStatus(ChangeRequestProto.UpdateChangeRequestStatusRequest.newBuilder()
        .setId(1)
        .setStatus(ChangeRequestProto.ChangeStatus.CHANGE_STATUS_RETURNED)
        .build(), out);

    assertNull(out.error);
    assertEquals(ChangeRequestProto.ChangeStatus.CHANGE_STATUS_RETURNED, out.value.getStatus());
  }

  @Test
  void updateStatusRejectsAnUnspecifiedStatus() {
    Recorder<ChangeRequestProto.ChangeRequest> out = new Recorder<>();

    service.updateStatus(ChangeRequestProto.UpdateChangeRequestStatusRequest.newBuilder()
        .setId(1).build(), out);

    assertEquals(Status.Code.INVALID_ARGUMENT, out.code());
    verify(repo, never()).save(any());
  }

  @Test
  void updateStatusNotFound() {
    when(repo.findById(1)).thenReturn(Optional.empty());
    Recorder<ChangeRequestProto.ChangeRequest> out = new Recorder<>();

    service.updateStatus(ChangeRequestProto.UpdateChangeRequestStatusRequest.newBuilder()
        .setId(1)
        .setStatus(ChangeRequestProto.ChangeStatus.CHANGE_STATUS_RETURNED)
        .build(), out);

    assertEquals(Status.Code.NOT_FOUND, out.code());
  }

  @Test
  void deleteRemovesTheRequest() {
    when(repo.existsById(1)).thenReturn(true);
    Recorder<Empty> out = new Recorder<>();

    service.delete(id(1), out);

    verify(repo).deleteById(1);
    assertTrue(out.completed);
  }

  @Test
  void deleteNotFound() {
    when(repo.existsById(1)).thenReturn(false);
    Recorder<Empty> out = new Recorder<>();

    service.delete(id(1), out);

    assertEquals(Status.Code.NOT_FOUND, out.code());
    verify(repo, never()).deleteById(any());
  }

  // repo is a mock (fake made by Mockito), so no database used.
  // Service accepts because the repository is injected through the constructor (dependency injection):D
  // when(...) sets what the mock returns, verify(...) checks how it was called,and Recorder keeps the gRPC answer so to check it.

  // The requester sent by .NET must reach the query. Other filters stay null.
  @Test
  void getManyPassesTheRequester() {
    service.getMany(ChangeRequestProto.GetManyChangeRequestsRequest.newBuilder()
        .setRequestedBy(7)
        .build(), new Recorder<>());

    verify(repo).findFiltered(null, null, null, 7);
  }

  // Helper: builds the same Update message for several tests.
  private static ChangeRequestProto.UpdateChangeRequestRequest resubmit(
      ChangeRequestProto.ChangeStatus status) {
    return ChangeRequestProto.UpdateChangeRequestRequest.newBuilder()
        .setId(1)
        .setPayloadJson("{\"titleEn\":\"Fixed\"}")
        .setStatus(status)
        .build();
  }

  // Normal case: a returned request gets the new payload and status.
  @Test
  void updateReplacesThePayloadAndStatus() {
    ChangeRequest returned = pending();
    returned.updateStatus(ChangeStatus.RETURNED);
    when(repo.findById(1)).thenReturn(Optional.of(returned));
    // The mock's save gives back the same object it received.
    when(repo.save(any())).thenAnswer(i -> i.getArgument(0));
    Recorder<ChangeRequestProto.ChangeRequest> out = new Recorder<>();

    service.update(resubmit(ChangeRequestProto.ChangeStatus.CHANGE_STATUS_PENDING), out);

    assertNull(out.error);
    assertEquals("{\"titleEn\":\"Fixed\"}", out.value.getPayloadJson());
    assertEquals(ChangeRequestProto.ChangeStatus.CHANGE_STATUS_PENDING, out.value.getStatus());
  }

  // Unknown id: the answer is NOT_FOUND and nothing is saved.
  @Test
  void updateNotFound() {
    when(repo.findById(1)).thenReturn(Optional.empty());
    Recorder<ChangeRequestProto.ChangeRequest> out = new Recorder<>();

    service.update(resubmit(ChangeRequestProto.ChangeStatus.CHANGE_STATUS_PENDING), out);

    assertEquals(Status.Code.NOT_FOUND, out.code());
    verify(repo, never()).save(any());
  }

  // Missing status: the answer is INVALID_ARGUMENT and nothing is saved.
  @Test
  void updateRejectsAnUnspecifiedStatus() {
    Recorder<ChangeRequestProto.ChangeRequest> out = new Recorder<>();

    service.update(resubmit(ChangeRequestProto.ChangeStatus.CHANGE_STATUS_UNSPECIFIED), out);

    assertEquals(Status.Code.INVALID_ARGUMENT, out.code());
    verify(repo, never()).save(any());
  }
}