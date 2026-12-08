package com.clearshore.data.service;

import com.clearshore.data.entity.ReferenceAdjustment;
import com.clearshore.data.generated.ReferenceProto;
import com.clearshore.data.repository.ReferenceAdjustmentRepository;
import com.clearshore.data.repository.ReferenceAdjustmentRepository.ReferenceTotalView;
import com.google.protobuf.Empty;
import io.grpc.Status;
import org.junit.jupiter.api.Test;
import org.springframework.dao.DataIntegrityViolationException;

import java.math.BigDecimal;
import java.util.Optional;

import static org.junit.jupiter.api.Assertions.assertEquals;
import static org.junit.jupiter.api.Assertions.assertNull;
import static org.junit.jupiter.api.Assertions.assertTrue;
import static org.mockito.ArgumentMatchers.any;
import static org.mockito.Mockito.mock;
import static org.mockito.Mockito.never;
import static org.mockito.Mockito.verify;
import static org.mockito.Mockito.when;

class ReferenceGrpcServiceTest {

  private final ReferenceAdjustmentRepository adjustments = mock(ReferenceAdjustmentRepository.class);
  private final ReferenceGrpcService service = new ReferenceGrpcService(adjustments);

  private static ReferenceProto.CreateReferenceAdjustmentRequest create(double km, int sourceRequestId) {
    return ReferenceProto.CreateReferenceAdjustmentRequest.newBuilder()
        .setKilometersChanged(km).setSourceRequestId(sourceRequestId).build();
  }

  private void savingReturnsTheArgument() {
    when(adjustments.saveAndFlush(any())).thenAnswer(i -> i.getArgument(0));
  }

  @Test
  void getTotalReadsTheView() {
    ReferenceTotalView view = mock(ReferenceTotalView.class);
    when(view.getTotalKm()).thenReturn(new BigDecimal("1234.50"));
    when(view.getYearsOfExperience()).thenReturn(19);
    when(adjustments.readTotal()).thenReturn(view);
    Recorder<ReferenceProto.ReferenceTotal> out = new Recorder<>();

    service.getTotal(Empty.getDefaultInstance(), out);

    assertNull(out.error);
    assertTrue(out.completed);
    assertEquals(1234.5, out.value.getTotalKm());
    assertEquals(19, out.value.getYearsOfExperience());
  }

  @Test
  void getTotalMapsAnUnexpectedErrorToInternal() {
    when(adjustments.readTotal()).thenThrow(new IllegalStateException("db down"));
    Recorder<ReferenceProto.ReferenceTotal> out = new Recorder<>();

    service.getTotal(Empty.getDefaultInstance(), out);

    assertEquals(Status.Code.INTERNAL, out.code());
  }

  @Test
  void createStoresAnAddition() {
    when(adjustments.findBySourceRequestId(7)).thenReturn(Optional.empty());
    savingReturnsTheArgument();
    Recorder<ReferenceProto.ReferenceAdjustment> out = new Recorder<>();

    service.createAdjustment(create(25.5, 7), out);

    assertNull(out.error);
    assertTrue(out.completed);
    assertEquals(25.5, out.value.getKilometersChanged());
    verify(adjustments).saveAndFlush(any());
  }

  @Test
  void createStoresASubtractionAsNegative() {
    when(adjustments.findBySourceRequestId(7)).thenReturn(Optional.empty());
    savingReturnsTheArgument();
    Recorder<ReferenceProto.ReferenceAdjustment> out = new Recorder<>();

    service.createAdjustment(create(-10.25, 7), out);

    assertNull(out.error);
    assertEquals(-10.25, out.value.getKilometersChanged());
  }

  @Test
  void repeatingTheSameSourceRequestReturnsTheExistingAdjustment() {
    when(adjustments.findBySourceRequestId(7)).thenReturn(Optional.of(new ReferenceAdjustment(25.5, 7)));
    Recorder<ReferenceProto.ReferenceAdjustment> out = new Recorder<>();

    service.createAdjustment(create(25.5, 7), out);

    assertNull(out.error);
    assertEquals(25.5, out.value.getKilometersChanged());
    verify(adjustments, never()).saveAndFlush(any());
  }

  @Test
  void createRejectsZeroKilometers() {
    when(adjustments.findBySourceRequestId(7)).thenReturn(Optional.empty());
    Recorder<ReferenceProto.ReferenceAdjustment> out = new Recorder<>();

    service.createAdjustment(create(0, 7), out);

    assertEquals(Status.Code.INVALID_ARGUMENT, out.code());
    verify(adjustments, never()).saveAndFlush(any());
  }

  @Test
  void createRejectsAChangeThatRoundsToZero() {
    when(adjustments.findBySourceRequestId(7)).thenReturn(Optional.empty());
    Recorder<ReferenceProto.ReferenceAdjustment> out = new Recorder<>();

    service.createAdjustment(create(0.001, 7), out);

    assertEquals(Status.Code.INVALID_ARGUMENT, out.code());
  }

  @Test
  void createRejectsKilometersThatDoNotFitTheColumn() {
    when(adjustments.findBySourceRequestId(7)).thenReturn(Optional.empty());
    Recorder<ReferenceProto.ReferenceAdjustment> out = new Recorder<>();

    service.createAdjustment(create(-1_000_000, 7), out);

    assertEquals(Status.Code.INVALID_ARGUMENT, out.code());
    verify(adjustments, never()).saveAndFlush(any());
  }

  @Test
  void createRejectsAMissingSourceRequestId() {
    Recorder<ReferenceProto.ReferenceAdjustment> out = new Recorder<>();

    service.createAdjustment(create(5, 0), out);

    assertEquals(Status.Code.INVALID_ARGUMENT, out.code());
    verify(adjustments, never()).saveAndFlush(any());
  }

  @Test
  void twoCreatesAtTheSameTimeReturnTheWinner() {
    ReferenceAdjustment winner = new ReferenceAdjustment(5, 7);
    when(adjustments.findBySourceRequestId(7)).thenReturn(Optional.empty(), Optional.of(winner));
    when(adjustments.saveAndFlush(any())).thenThrow(new DataIntegrityViolationException("duplicate"));
    Recorder<ReferenceProto.ReferenceAdjustment> out = new Recorder<>();

    service.createAdjustment(create(5, 7), out);

    assertNull(out.error);
    assertEquals(5.0, out.value.getKilometersChanged());
  }

  @Test
  void aDatabaseErrorWithoutAWinnerIsInvalidArgument() {
    when(adjustments.findBySourceRequestId(7)).thenReturn(Optional.empty());
    when(adjustments.saveAndFlush(any())).thenThrow(new DataIntegrityViolationException("check failed"));
    Recorder<ReferenceProto.ReferenceAdjustment> out = new Recorder<>();

    service.createAdjustment(create(5, 7), out);

    assertEquals(Status.Code.INVALID_ARGUMENT, out.code());
  }

  @Test
  void getBySourceRequestFindsIt() {
    when(adjustments.findBySourceRequestId(7)).thenReturn(Optional.of(new ReferenceAdjustment(-3, 7)));
    Recorder<ReferenceProto.ReferenceAdjustment> out = new Recorder<>();

    service.getAdjustmentBySourceRequest(ReferenceProto.ReferenceSourceRequest.newBuilder().setId(7).build(), out);

    assertNull(out.error);
    assertEquals(-3.0, out.value.getKilometersChanged());
  }

  @Test
  void getBySourceRequestIsNotFoundWhenThereIsNone() {
    when(adjustments.findBySourceRequestId(7)).thenReturn(Optional.empty());
    Recorder<ReferenceProto.ReferenceAdjustment> out = new Recorder<>();

    service.getAdjustmentBySourceRequest(ReferenceProto.ReferenceSourceRequest.newBuilder().setId(7).build(), out);

    assertEquals(Status.Code.NOT_FOUND, out.code());
  }
}