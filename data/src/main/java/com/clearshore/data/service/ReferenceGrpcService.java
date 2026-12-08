package com.clearshore.data.service;

import com.clearshore.data.entity.ReferenceAdjustment;
import com.clearshore.data.generated.ReferenceDataGrpc;
import com.clearshore.data.generated.ReferenceProto;
import com.clearshore.data.mapper.ReferenceMapper;
import com.clearshore.data.repository.ReferenceAdjustmentRepository;
import com.google.protobuf.Empty;
import io.grpc.Status;
import io.grpc.stub.StreamObserver;
import org.slf4j.Logger;
import org.slf4j.LoggerFactory;
import org.springframework.dao.DataIntegrityViolationException;
import org.springframework.grpc.server.service.GrpcService;

import java.util.Optional;

@GrpcService
public class ReferenceGrpcService extends ReferenceDataGrpc.ReferenceDataImplBase {

  private static final Logger log = LoggerFactory.getLogger(ReferenceGrpcService.class);

  private final ReferenceAdjustmentRepository adjustments;

  public ReferenceGrpcService(ReferenceAdjustmentRepository adjustments) {
    this.adjustments = adjustments;
  }

  // Country data plus adjustments, read from the reference_total view.
  @Override
  public void getTotal(Empty request, StreamObserver<ReferenceProto.ReferenceTotal> out) {
    try {
      out.onNext(ReferenceMapper.toProto(adjustments.readTotal()));
      out.onCompleted();
    } catch (RuntimeException e) {
      log.error("Could not read the reference total", e);
      out.onError(Status.INTERNAL.withDescription("Could not read the reference total").asRuntimeException());
    }
  }

  // Safe to repeat: the same source_request_id returns the adjustment it already made.
  // Java only stores. The rule "not below the countries" is checked by the .NET server.
  @Override
  public void createAdjustment(ReferenceProto.CreateReferenceAdjustmentRequest r,
      StreamObserver<ReferenceProto.ReferenceAdjustment> out) {
    try {
      if (r.getSourceRequestId() <= 0) {
        throw new IllegalArgumentException("A reference adjustment needs a source_request_id");
      }
      Optional<ReferenceAdjustment> existing = adjustments.findBySourceRequestId(r.getSourceRequestId());
      if (existing.isPresent()) {
        reply(out, existing.get());
        return;
      }
      ReferenceAdjustment adjustment = new ReferenceAdjustment(r.getKilometersChanged(), r.getSourceRequestId());
      reply(out, adjustments.saveAndFlush(adjustment));
    } catch (DataIntegrityViolationException e) {
      // Two identical creates at the same time: the other one won, so return its adjustment.
      Optional<ReferenceAdjustment> winner = adjustments.findBySourceRequestId(r.getSourceRequestId());
      if (winner.isPresent()) {
        reply(out, winner.get());
      } else {
        out.onError(Status.INVALID_ARGUMENT.withDescription(e.getMessage()).asRuntimeException());
      }
    } catch (IllegalArgumentException e) {
      out.onError(Status.INVALID_ARGUMENT.withDescription(e.getMessage()).asRuntimeException());
    } catch (RuntimeException e) {
      log.error("Could not create the reference adjustment", e);
      out.onError(Status.INTERNAL.withDescription("Could not create the reference adjustment").asRuntimeException());
    }
  }

  @Override
  public void getAdjustmentBySourceRequest(ReferenceProto.ReferenceSourceRequest r,
      StreamObserver<ReferenceProto.ReferenceAdjustment> out) {
    try {
      Optional<ReferenceAdjustment> found = adjustments.findBySourceRequestId(r.getId());
      if (found.isEmpty()) {
        out.onError(Status.NOT_FOUND
            .withDescription("No adjustment came from request " + r.getId()).asRuntimeException());
        return;
      }
      reply(out, found.get());
    } catch (RuntimeException e) {
      log.error("Could not read the reference adjustment", e);
      out.onError(Status.INTERNAL.withDescription("Could not read the reference adjustment").asRuntimeException());
    }
  }

  private static void reply(StreamObserver<ReferenceProto.ReferenceAdjustment> out, ReferenceAdjustment adjustment) {
    out.onNext(ReferenceMapper.toProto(adjustment));
    out.onCompleted();
  }
}